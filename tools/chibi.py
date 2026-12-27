"""画具：可以摆姿势的隐德来希、小蝙蝠、镰刀、常用道具和背景。粗墨线 + 两档色块。单位约等于 500×380 画布的像素。"""
import math, random
INK = '#160d17'
SKIN, SKIN2, HAIR, HAIR2, HAIR3 = '#fde6da', '#e8b3a8', '#4a3038', '#2f1c25', '#7a5058'
HAT, HAT2, HAT3 = '#7b5132', '#4f301f', '#9d7048'
COAT, COAT2, COAT3, LINING, LINING2 = '#3157e8', '#1f2fa6', '#6f93ff', '#f0992d', '#b8611c'
SUIT, SUIT2, BOOT, BOOT2 = '#efe2cd', '#c7ab97', '#5a3a35', '#38211f'
RED, RED2, RED3, ROSE, ROSE2 = '#d81e3f', '#8c0f2c', '#ff5c6e', '#ff9db0', '#d9607c'
BONE, BONE2, GOLD, GOLD2, GOLD3 = '#fff6ea', '#d9c3b8', '#ffc83d', '#e0851f', '#fff0a8'
STEEL, STEEL2, IRON, IRON2, LILAC = '#f2efff', '#b6b2dd', '#3b3340', '#241d29', '#cfc8ff'
_n = [0]
def uid(): _n[0] += 1; return f'c{_n[0]}'
def P(d, f=INK, s=None, w=0, x=''): return f'<path d="{d}" fill="{f or "none"}"' + (f' stroke="{s}" stroke-width="{w}"' if s else '') + f' {x}/>'
def L(d, s=INK, w=5, x=''): return P(d, None, s, w, x)
def G(b, x=0, y=0, s=1, r=0, o=1, flip=False, sy=None):
    return f'<g transform="translate({x} {y}) rotate({r}) scale({-s if flip else s} {s if sy is None else sy})"' + (f' opacity="{o}"' if o != 1 else '') + f'>{b}</g>'
def C(x, y, r, f=INK, s=None, w=0, o=1): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{f or "none"}" opacity="{o}"' + (f' stroke="{s}" stroke-width="{w}"' if s else '') + '/>'
def El(x, y, a, b, f=INK, s=None, w=0, o=1, r=0): return f'<ellipse cx="{x}" cy="{y}" rx="{a}" ry="{b}" fill="{f or "none"}" opacity="{o}" transform="rotate({r} {x} {y})"' + (f' stroke="{s}" stroke-width="{w}"' if s else '') + '/>'
def cel(d, base, shade, sh, w=5, hi='', ink=INK):
    """一块颜色：底色 + 裁在轮廓内的阴影（sh 是路径或现成图形）+ 高光 + 墨线。"""
    i = uid(); inner = P(sh, shade) if sh and sh[0] == 'M' else (sh or '')
    return f'<clipPath id="{i}"><path d="{d}"/></clipPath>' + P(d, base) + f'<g clip-path="url(#{i})">{inner}{hi}</g>' + (L(d, ink, w) if w else '')
def clip(d, b): i = uid(); return f'<clipPath id="{i}"><path d="{d}"/></clipPath><g clip-path="url(#{i})">{b}</g>'
def poly(pts): return 'M' + ' L'.join(f'{x:.1f} {y:.1f}' for x, y in pts) + ' Z'
def tube(p0, p1, p2, w0, w1, w2, base, shade, side=0, w=5, a=0, b=1):
    """经过 p1 的弯管，三处半宽 w0 w1 w2。用来画袖子、手臂、腿、尾巴。"""
    cx, cy = 2*p1[0] - (p0[0]+p2[0])/2, 2*p1[1] - (p0[1]+p2[1])/2; l, r, m = [], [], []; n = 14
    for i in range(n + 1):
        t = a + (b-a)*i/n; x = (1-t)**2*p0[0] + 2*t*(1-t)*cx + t*t*p2[0]; y = (1-t)**2*p0[1] + 2*t*(1-t)*cy + t*t*p2[1]
        dx = 2*(1-t)*(cx-p0[0]) + 2*t*(p2[0]-cx); dy = 2*(1-t)*(cy-p0[1]) + 2*t*(p2[1]-cy); q = math.hypot(dx, dy) or 1; nx, ny = -dy/q, dx/q
        k = w0 + (w1-w0)*2*t if t < .5 else w1 + (w2-w1)*(2*t-1); l.append((x+nx*k, y+ny*k)); r.append((x-nx*k, y-ny*k)); m.append((x+nx*k*.15, y+ny*k*.15))
    low = l if (side or (1 if sum(p[1] for p in l) > sum(p[1] for p in r) else -1)) > 0 else r
    if low is r: m = [(2*(u[0]+v[0])/2 - q[0], u[1]+v[1] - q[1]) for u, v, q in zip(l, r, m)]
    return cel(poly(l + r[::-1]), base, shade, poly(low + m[::-1]), w)

# ───────── 头 ─────────
def eye(x, y, kind, k=1, c=RED):
    """k 是横向压缩，侧脸时远的那只眼更窄。"""
    if kind == 'happy': b = L('M-20 6 Q0 -22 20 6', INK, 6)
    elif kind == 'calm': b = L('M-20 -2 Q0 16 20 -2 M-18 4 l-7 5 M18 4 l7 5', INK, 5.5)
    elif kind == 'shut': b = L('M-18 -10 L10 0 L-18 11', INK, 6)
    elif kind == 'dot': b = El(0, 2, 5, 8)
    elif kind == 'spiral': b = C(0, 0, 21, BONE, INK, 4) + L('M0 0 a5 5 0 0 1 9 2 a9 9 0 0 1 -17 1 a13 13 0 0 1 25 -4', RED, 3.5)
    elif kind == 'star': b = P('M0 -24 L6 -7 L24 0 L6 7 L0 24 L-6 7 L-24 0 L-6 -7 Z', GOLD, INK, 4)
    elif kind == 'heart': b = P('M0 20 C-28 0 -20 -24 0 -10 C20 -24 28 0 0 20 Z', RED3, INK, 4)
    else:
        h = {'open': 27, 'wide': 31, 'half': 27, 'angry': 27, 'glow': 26, 'cry': 27}[kind]; i = uid(); w = 19 if kind != 'wide' else 22
        ball = f'M{-w} 0 C{-w} {-h*1.15} {w} {-h*1.15} {w} 0 C{w} {h*1.05} {-w} {h*1.05} {-w} 0 Z'
        iris = '#ff3650' if kind == 'glow' else c
        b = P(ball, BONE) + f'<clipPath id="{i}"><path d="{ball}"/></clipPath><g clip-path="url(#{i})">' + (El(0, 3, 9, 11, iris) + El(0, 3, 3.5, 5, INK) if kind == 'wide' else El(0, 2, 15.5, 22, iris) + P('M-20 -30 H20 V-2 Q0 -12 -20 -2 Z', RED2) + El(0, 3, 6, 10, INK) + El(0, 17, 9, 5, ROSE)) + '</g>' + C(-6, -10, 5.5, BONE) + C(6, 9, 2.6, BONE)
        if kind == 'half': b += P(f'M{-w-3} {-h-4} H{w+3} V-4 Q0 -8 {-w-3} -4 Z', SKIN) + L(f'M{-w-3} -4 Q0 -9 {w+3} -4', INK, 7)
        elif kind == 'angry': b += P(f'M{-w-4} {-h-6} H{w+6} V2 L{-w-4} -18 Z', SKIN) + L(f'M{-w-4} -17 L{w+4} 0', INK, 8)
        else: b += L(f'M{-w-4} -5 C{-w+1} {-h-3} {w-1} {-h-3} {w+4} -5', INK, 7)
        if kind == 'cry': b += P(f'M{-w} 12 Q0 34 {w} 12 L{w-3} 52 Q0 62 {-w+3} 52 Z', '#8fd6ff', INK, 3.5)
    return G(b, x, y, k, 0, 1, False, 1)
MOUTH = dict(smile=L('M-11 0 Q0 10 11 0', INK, 4.5), flat=L('M-8 2 H8', INK, 4.5), frown=L('M-11 6 Q0 -5 11 6', INK, 4.5), smirk=L('M-11 4 Q4 8 13 -4', INK, 4.5) + P('M3 5 l3 8 l5 -11 Z', BONE, INK, 2.5),
    open=P('M-15 -3 Q0 -7 15 -3 Q12 22 0 22 Q-12 22 -15 -3 Z', '#7a1428', INK, 4.5) + P('M-8 14 Q0 7 8 14 Q4 20 0 20 Q-4 20 -8 14 Z', RED3) + P('M-11 -3 l3 8 l4 -9 Z', BONE), o=El(0, 5, 6, 8, '#7a1428', INK, 4), tongue=L('M-11 0 Q0 8 11 0', INK, 4.5) + P('M-2 4 Q-2 18 5 17 Q11 15 8 3 Z', RED3, INK, 3.5),
    yell=P('M-20 -6 Q0 -14 20 -6 Q19 32 0 33 Q-19 32 -20 -6 Z', '#7a1428', INK, 5) + P('M-11 24 Q0 12 11 24 Q5 31 0 31 Q-5 31 -11 24 Z', RED3) + P('M-15 -7 l4 11 l6 -13 Z M15 -7 l-4 11 l-6 -13 Z', BONE), wobble=L('M-13 3 q4 -7 7 0 t7 0 t7 0', INK, 4.5), cat=L('M-12 0 q6 9 12 0 q6 9 12 0', INK, 4.5), none='')
def hair_back(hair=0): return cel(f'M-72 -44 C-104 {10} -96 70 {-88-hair*50} {104-hair*46} C{-60-hair*30} {112-hair*30} -40 100 -30 74 L34 74 C48 104 {66-hair*20} 116 {86-hair*30} {104-hair*46} C104 60 100 4 74 -44 Z', HAIR, HAIR2, 'M-40 -10 H60 V130 H-40 Z')
def ear(q, t=0): return G(cel('M0 -13 Q30 -40 62 -40 Q46 -4 6 17 Z', SKIN, SKIN2, 'M10 2 Q30 -14 50 -30 Q40 -2 8 12 Z'), q*66 - t*.5, 12, 1, 0, 1, q < 0) + C(q*80 - t*.5, 30, 5, GOLD, INK, 3)
FACE = cel('M-70 -26 C-76 32 -46 66 0 70 C46 66 76 32 70 -26 C60 -70 -60 -70 -70 -26 Z', SKIN, SKIN2, f'M-80 -80 H80 V-14 C40 4 -40 4 -80 -14 Z')
def bangs(t=0): return cel(f'M-80 26 C-90 -40 -60 -84 0 -84 C60 -84 90 -40 80 26 C72 22 66 8 62 -10 L52 22 C46 8 42 -4 40 -20 L{26+t*.3} 18 C16 2 8 -10 4 -26 C-6 -8 -18 2 -36 6 C-32 -4 -30 -12 -32 -20 C-46 -6 -58 8 -62 28 C-68 28 -74 30 -80 26 Z', HAIR, HAIR2, 'M-90 -90 H90 V-44 Q0 -26 -90 -44 Z', 5, L('M-54 -30 Q-24 -46 14 -40 M26 -38 l16 4', HAIR3, 6))
def HATTED(t=0, u=0): return G(cel('M-66 -20 C-74 -86 -30 -104 14 -98 C62 -92 82 -60 70 -18 Z', HAT, HAT2, 'M-80 -30 C-20 -56 40 -52 80 -30 V0 H-80 Z', 5, P('M-40 -84 Q-10 -102 24 -92 Q-8 -88 -30 -66 Z', HAT3)) + P('M-67 -34 Q0 -58 71 -34 L70 -20 Q0 -42 -66 -18 Z', COAT2, INK, 4)
            + cel('M-108 6 C-96 -26 -50 -42 4 -42 C62 -42 100 -26 112 4 C76 -12 40 -18 0 -17 C-40 -17 -76 -10 -108 6 Z', HAT, HAT2, 'M-110 10 C-60 -24 60 -26 114 8 L110 20 H-110 Z', 5), t*.3, -48 + u*.5, 1, -7)
def head(x=0, y=0, s=1, r=0, eyes='open', mouth='smile', turn=0, brow=0, hat=True, blush=False, hair=0, flip=False, look2=None, up=0, dark=False, extra='', ears=False):
    """turn -1..1 侧脸；up 抬头(负)/低头(正)；hair 头发飘起的幅度；look2 另一只眼的样子。"""
    t = turn * 20; u = up * 12
    back = hair_back(hair)
    face = FACE
    e = eye(-29 + t, 14 + u, eyes, 1 - max(0, -turn)*.3) + eye(31 + t, 14 + u, look2 or eyes, 1 - max(0, turn)*.3) if look2 != 'none' else eye(-29 + t, 14 + u, eyes)
    m = G(MOUTH[mouth], 2 + t*1.15, 42 + u) + (El(-46 + t, 36 + u, 11, 6, ROSE, o=.85) + El(48 + t, 36 + u, 11, 6, ROSE, o=.85) if blush else '')
    b = '' if not brow else L(f'M{-46+t} {-26+u-brow*5} L{-16+t} {-24+u+brow*8} M{48+t} {-26+u-brow*5} L{18+t} {-24+u+brow*8}', HAIR2, 5)
    bang = bangs(t)
    h = ''
    if hat: h = HATTED(t, u)
    if ears: h = ''.join(G(cel('M-26 14 L-10 -62 Q20 -30 30 8 Z', HAIR, HAIR2, 'M4 -60 L34 14 H8 Z') + P('M-10 4 L-4 -36 Q10 -18 14 2 Z', ROSE, INK, 3), q*46, -72, 1, q*14, 1, q < 0) for q in (-1, 1)) + L('M-70 -58 Q0 -104 70 -58', GOLD, 6)
    b2 = back + ear(-1, t) + ear(1, t) + face + m + e + b + bang + h + extra
    if dark: b2 = f'<g filter="url(#shade)">{b2}</g>'
    return G(b2, x, y, s, r, 1, flip)
def back_head(x=0, y=0, s=1, r=0, hair=0, hat=True):
    """背影。"""
    b = cel(f'M-78 -40 C-104 20 -96 70 {-84-hair*50} {112-hair*40} C-40 126 40 126 {84-hair*50} {112-hair*40} C96 70 104 20 78 -40 Z', HAIR, HAIR2, 'M10 -40 H110 V140 H30 Q40 60 10 -40 Z', 5, L('M-46 10 Q-54 60 -44 100 M-8 10 Q-10 60 -4 106', HAIR3, 5))
    b += cel('M-80 -20 C-90 -100 -40 -122 0 -122 C50 -122 92 -96 80 -20 Z', HAT, HAT2, 'M20 -130 H100 V0 H40 Q50 -70 20 -130 Z') + cel('M-116 -4 C-96 -48 96 -48 116 -4 C70 12 -70 12 -116 -4 Z', HAT, HAT2, 'M-116 -4 C-60 -18 60 -18 116 -4 V20 H-116 Z') if hat else ''
    return G(b, x, y, s, r)

# ───────── 手、脚 ─────────
def hand(x, y, r=0, s=1, kind='fist', flip=False, c=SKIN, c2=SKIN2):
    """朝 +x 方向伸出。"""
    if kind == 'fist': b = cel('M-8 -15 C6 -22 26 -18 28 -4 C30 12 20 20 4 19 C-8 18 -14 10 -8 -15 Z', c, c2, 'M-14 8 Q10 16 30 0 V26 H-14 Z') + L('M12 -12 q8 2 13 1 M12 -3 q9 2 15 1 M11 6 q8 2 13 0', INK, 3)
    elif kind == 'open': b = cel('M-10 -12 C0 -18 6 -34 14 -34 C20 -33 17 -22 16 -17 L40 -22 C48 -22 47 -13 40 -12 L22 -8 L48 -6 C55 -4 53 4 47 4 L22 3 L42 10 C48 14 43 20 37 18 L18 13 L30 24 C33 30 26 33 21 29 L4 18 C-6 18 -14 8 -10 -12 Z', c, c2, 'M-14 6 L20 10 L50 22 V40 H-14 Z')
    elif kind == 'point': b = cel('M-8 -14 C4 -20 14 -17 20 -13 L48 -14 C56 -13 56 -4 48 -4 L26 -2 C30 10 20 20 4 19 C-8 18 -14 10 -8 -14 Z', c, c2, 'M-14 8 Q10 16 30 2 V26 H-14 Z') + L('M14 4 q7 2 11 0', INK, 3)
    elif kind == 'v': b = cel('M-8 -12 L6 -16 L30 -42 C38 -46 43 -38 38 -32 L22 -12 L50 -20 C58 -20 58 -11 51 -9 L26 0 C28 12 18 20 4 19 C-8 18 -14 10 -8 -12 Z', c, c2, 'M-14 8 Q10 16 30 2 V26 H-14 Z')
    return G(b, x, y, s, r, 1, False, -s if flip else s)
def arm(sh, el, wr, k='fist', hr=None, s=1, hs=1, bare=False, cuff=True, flip=False):
    """手臂：肩、肘、腕。外套袖子越往下越宽。"""
    a = math.degrees(math.atan2(wr[1]-el[1], wr[0]-el[0])) if hr is None else hr
    d = math.radians(math.degrees(math.atan2(wr[1]-el[1], wr[0]-el[0]))); tip = (wr[0] + math.cos(d)*9*s, wr[1] + math.sin(d)*9*s)
    if bare: return tube(sh, el, wr, 10*s, 9*s, 8*s, SKIN, SKIN2) + hand(*tip, a, hs, k, flip)
    n = (-math.sin(d), math.cos(d)); w = 25*s
    return hand(*tip, a, hs, k, flip) + tube(sh, el, wr, 15*s, 20*s, w, COAT, COAT2) + (P(poly([(wr[0]+n[0]*w, wr[1]+n[1]*w), (wr[0]-n[0]*w, wr[1]-n[1]*w), (wr[0]-n[0]*w - math.cos(d)*9*s, wr[1]-n[1]*w - math.sin(d)*9*s), (wr[0]+n[0]*w - math.cos(d)*9*s, wr[1]+n[1]*w - math.sin(d)*9*s)]), LINING, INK, 4) if cuff else '')
def leg(hip, kn, an, fr=0, flip=False, s=1):
    d = math.degrees(math.atan2(an[1]-kn[1], an[0]-kn[0])) - 90
    foot = G(cel('M-13 -12 H13 L14 2 C28 4 40 10 40 20 L-14 20 Z', BOOT, BOOT2, 'M-14 8 H44 V24 H-14 Z') + P('M-15 18 H41 V25 H12 L8 21 L-2 21 L-2 32 H-15 Z', COAT2, INK, 4), an[0], an[1], s, d + fr, 1, flip)
    return tube(hip, kn, an, 15*s, 14*s, 12*s, SKIN, SKIN2) + foot + tube(hip, kn, an, 16*s, 17*s, 16*s, BOOT, BOOT2, a=.34) + L(f'M0 0', INK, 1)

# ───────── 全身 ─────────
def coat_back(w=0, view='front'): return cel(f'M-36 6 C-62 40 {-74+w} 96 {-86+w*1.7} {146-abs(w)*.35} C{-50+w*1.4} {158-abs(w)*.2} {-26+w} {136} {w*.8} {142} C{30+w} {150} {52+w*1.4} {158-abs(w)*.2} {86+w*1.7} {146-abs(w)*.35} C{76+w} 96 62 40 36 6 Z', LINING if view == 'front' else COAT, LINING2 if view == 'front' else COAT2, f'M-30 0 H40 V110 Q0 90 -40 110 Z' if view == 'front' else f'M10 0 H140 V170 H{30+w} Q40 80 10 0 Z')
SUITED = (P('M-9 -14 H9 V14 H-9 Z', SKIN2, INK, 4)
    + cel('M-32 6 Q0 18 32 6 L30 66 Q36 96 38 116 L5 118 L0 106 L-5 118 L-38 116 Q-36 96 -30 66 Z', SUIT, SUIT2, 'M4 0 H44 V130 H16 Q22 60 4 0 Z') + P('M-32 64 Q0 74 32 64 L32 76 Q0 86 -32 76 Z', BOOT2, INK, 3.5) + P('M-8 69 h15 v13 h-15 Z', GOLD, INK, 3) + L('M0 20 V60', SUIT2, 3) + L('M-14 6 Q0 16 14 6', INK, 6) + L('M0 14 V34 M-6 22 H6', IRON, 4))
def flap(q, w=0): return cel(f'M-38 4 C-58 40 {-66+w} 90 {-78+w*1.5} 128 L{-46+w} 134 C{-40+w*.5} 90 -34 50 -26 8 Z', COAT, COAT2, f'M-46 60 L-20 0 V140 H{-60+w} Z') if q < 0 else cel(f'M38 4 C58 40 {66+w} 90 {78+w*1.5} 128 L{46+w} 134 C{40+w*.5} 90 34 50 26 8 Z', COAT, COAT2, f'M50 40 H120 V140 H{56+w} Z')
def lady(x, y, s=1, r=0, flip=False, H=None, la=((-34, 16), (-66, 50), (-60, 92)), ra=((34, 16), (66, 50), (60, 92)), lh='fist', rh='fist', lhr=None, rhr=None, ll=((-15, 100), (-20, 140), (-22, 182)), rl=((15, 100), (20, 140), (22, 182)), wind=0, back='', mid='', front='', arms='front', hp=(0, -66), hr=0, coat=True, lf=None, rf=None, headfront=True, view='front'):
    """脖子在原点，头在上。la/ra 肩肘腕，ll/rl 胯膝踝；back/mid/front 是夹在各层之间的道具。wind 外套下摆往左右飘。"""
    w = wind * 46; H = H or {}
    o = back
    if coat: o += coat_back(w, view)
    legs = leg(*ll, flip=(ll[2][0] < 0 if lf is None else lf)) + leg(*rl, flip=(rl[2][0] < 0 if rf is None else rf))
    o += legs if view == 'front' else ''
    if view == 'front':
        o += SUITED
        if coat: o += flap(-1, w) + flap(1, w)
        o += mid
        A = arm(*la, lh, lhr) + arm(*ra, rh, rhr)
        h = head(hp[0], hp[1], 1, hr, **H)
        o += (h + A) if arms == 'front' else (A + h) if arms == 'back' else (arm(*la, lh, lhr) + h + arm(*ra, rh, rhr)) if arms == 'split' else (arm(*ra, rh, rhr) + h + arm(*la, lh, lhr))
    else:
        o = legs + o + mid + arm(*la, lh, lhr) + arm(*ra, rh, rhr) + back_head(hp[0], hp[1], 1, hr, hair=H.get('hair', 0))
    return G(o + front, x, y, s, r, 1, flip)

# ───────── 蝙蝠、镰刀、道具 ─────────
def bat_wing(q, wings=1): u = -60*wings; return G(cel(f'M20 0 C50 {u-10} 90 {u-30} 138 {u-26} C130 {u+8} 132 {u+22} 122 {u+44} C112 {u+34} 100 {u+36} 94 {u+58} C82 {u+46} 68 {u+52} 60 {u+72} C48 {u+62} 34 40 20 34 Z', '#e9c79f', '#b98a63', f'M40 20 C70 {u+30} 100 {u+14} 136 {u-6} L130 {u+90} H20 Z', 5, L(f'M24 6 Q70 {u} 94 {u+56} M24 6 Q60 {u+10} 60 {u+70}', '#b98a63', 4)), 0, 0, 1, 0, 1, q < 0)
def bat_wings(wings): return bat_wing(-1, wings) + bat_wing(1, wings)
def bat(x, y, s=1, r=0, eyes='open', wings=1, mouth='cat', flip=False, c=BONE, c2=BONE2, extra=''):
    """小石榴。wings 1 展开 .. -1 垂下。"""
    w = bat_wings(wings)
    e = {'open': C(-15, 0, 7) + C(15, 0, 7) + C(-17, -3, 2.6, BONE) + C(13, -3, 2.6, BONE), 'happy': L('M-22 3 q7 -10 14 0 M8 3 q7 -10 14 0', INK, 4), 'angry': C(-15, 2, 7) + C(15, 2, 7) + L('M-25 -10 L-6 -3 M25 -10 L6 -3', INK, 5), 'wide': C(-15, 0, 10, BONE, INK, 4) + C(15, 0, 10, BONE, INK, 4) + C(-15, 0, 3) + C(15, 0, 3), 'shut': L('M-22 -5 l12 5 l-12 6 M22 -5 l-12 5 l12 6', INK, 4), 'calm': L('M-22 0 q7 7 14 0 M8 0 q7 7 14 0', INK, 4)}[eyes]
    ears = ''.join(G(cel('M-14 6 L0 -40 L20 0 Z', c, c2, 'M4 -40 L24 6 H8 Z') + P('M-4 0 L2 -24 L12 -2 Z', ROSE), q*24, -28, 1, q*12, 1, q < 0) for q in (-1, 1))
    b = w + ears + cel('M-44 0 C-46 -44 46 -44 44 0 C44 40 20 48 0 48 C-20 48 -44 40 -44 0 Z', c, c2, 'M-50 26 Q0 44 50 12 V60 H-50 Z', 5, P('M-44 -20 Q-20 -40 -6 -30 Q-20 -16 -40 -8 Z', '#c98a5a')) + e + G(MOUTH[mouth], 0, 13, .7) + El(-28, 12, 6, 4, ROSE) + El(28, 12, 6, 4, ROSE) + L('M-12 46 v9 M12 46 v9', INK, 5)
    return G(b + extra, x, y, s, r, 1, flip)
def scythe(x, y, s=1, r=0, flip=False, blade=STEEL, blade2=STEEL2, back=IRON, edge='', tag=True, glow=None, shaft=(IRON, '#6a5e70')):
    """机械镰刀。握柄竖直，刀在顶上朝右弯。原点在柄中间。"""
    gl = L('M0 180 V-150 M8 -196 C110 -222 210 -150 224 -34', glow, 26) if glow else ''
    b = gl + L('M0 186 V-150', INK, 17) + L('M0 184 V-150', shaft[0], 9) + L('M-2 180 V-150', shaft[1], 3) + P('M-11 60 h22 v26 h-22 Z M-11 -70 h22 v34 h-22 Z', shaft[0], INK, 4) + L('M-12 -120 Q-44 -90 -12 -40', INK, 4)
    b += cel('M-10 -146 C-14 -182 -4 -210 26 -216 L34 -190 C16 -186 12 -170 14 -146 Z', shaft[0], IRON2, 'M4 -220 H40 V-140 H6 Z')
    b += cel('M10 -218 C96 -250 214 -190 234 -30 L212 -34 C196 -110 130 -176 22 -180 Z', back, IRON2, 'M100 -230 L240 -60 V-20 H200 Q190 -120 100 -190 Z') + cel('M22 -186 C126 -186 194 -118 214 -30 C176 -96 116 -140 26 -152 Z', blade, blade2, 'M22 -160 C110 -160 176 -106 214 -30 L200 -20 L20 -130 Z') + edge
    if tag: b += L('M6 -188 L-16 -168', INK, 3) + G(P('M-9 0 H9 V38 H-9 Z', COAT, INK, 4) + L('M-3 10 h6 M-3 18 h6', BONE, 3), -20, -166, 1, 14)
    return G(b, x, y, s, r, 1, flip)
def flame(x, y, s=1, r=0, c=GOLD2, c2=GOLD, c3=GOLD3): return G(P('M0 -62 C10 -40 34 -26 30 4 C28 24 12 32 0 32 C-14 32 -30 22 -30 2 C-30 -16 -16 -22 -14 -38 C-6 -34 -4 -28 -4 -22 C2 -34 4 -48 0 -62 Z', c, INK, 5) + P('M2 -28 C8 -12 20 -6 18 10 C16 22 8 26 0 26 C-10 26 -18 20 -18 8 C-18 -4 -8 -8 -6 -18 C0 -12 2 -20 2 -28 Z', c2) + P('M0 0 C8 8 10 14 6 20 Q0 25 -6 20 C-10 14 -6 8 0 0 Z', c3), x, y, s, r)
def candle(x, y, h=100, w=36, lit=True, c=BONE, c2=BONE2, s=1, r=0, face=None, fl=1):
    """y 是底部。"""
    d = f'M{-w/2} {-h+6} Q0 {-h-8} {w/2} {-h+6} V-4 Q0 8 {-w/2} -4 Z'
    b = cel(d, c, c2, f'M{w*.1} {-h-10} H{w} V10 H{w*.1} Z') + cel(f'M{-w/2-2} {-h+4} Q0 {-h-12} {w/2+2} {-h+4} V{-h+26} q-5 14 -10 0 q-4 -10 -9 4 V{-h+48} q-6 14 -11 0 V{-h+22} q-5 -10 -9 0 q-4 8 -8 0 Z' if w > 30 else f'M{-w/2-2} {-h+4} Q0 {-h-10} {w/2+2} {-h+4} V{-h+20} q-6 14 -10 0 V{-h+16} q-5 -8 -9 2 Z', ROSE, ROSE2, f'M2 {-h-14} H{w} V{-h+60} H2 Z', 4)
    b += L(f'M0 {-h-2} v-12', INK, 4) + (flame(0, -h-42*fl, .9*fl) if lit else L(f'M0 {-h-18} q-12 -16 0 -30 q12 -16 0 -32', '#cfc6d6', 6))
    if face: b += {'happy': L(f'M-10 {-h*.42} q4 -7 8 0 M4 {-h*.42} q4 -7 8 0 M-3 {-h*.3} q4 5 8 0', INK, 3.2), 'cry': C(-7, -h*.42, 4) + C(8, -h*.42, 4) + L(f'M-3 {-h*.28} q4 -6 8 0', INK, 3.2) + P(f'M-10 {-h*.36} q-4 10 1 12 q5 -2 0 -12 Z', '#8fd6ff')}[face]
    return G(b, x, y, s, r)
def rose(x, y, s=1, r=0, c=RED, c2=RED2, c3=RED3, stem=0):
    b = (L(f'M0 20 Q-8 {60*stem} 4 {130*stem}', INK, 13) + L(f'M0 20 Q-8 {60*stem} 4 {130*stem}', '#3f8a55', 6) + cel(f'M-2 {70*stem} q34 -36 60 -6 q-26 28 -60 6 Z', '#3f8a55', '#23573a', f'M0 {70*stem} q30 -4 58 -4 v40 h-60 Z', 4) if stem else '')
    b += ''.join(G(cel('M-6 4 C-46 -4 -44 -58 -4 -56 C36 -60 48 -6 6 4 Z', c, c2, 'M4 -60 H50 V10 H0 Q22 -20 4 -60 Z'), 0, 0, 1, a) for a in (0, 72, 144, 216, 288))
    b += cel('M-30 -4 C-30 -34 30 -36 30 -2 C30 28 -28 30 -30 -4 Z', c, c2, 'M-30 0 Q0 26 30 -4 V34 H-30 Z') + L('M-18 -6 C-14 -24 20 -22 16 0 C12 16 -8 12 -6 0 C-4 -8 6 -8 6 0', INK, 4.5) + L('M-20 -16 Q-8 -28 8 -26', c3, 5)
    return G(b, x, y, s, r)
def petal(x, y, s=1, r=0, c=ROSE, c2=ROSE2): return G(cel('M0 -22 C26 -20 24 14 0 24 C-22 12 -24 -18 0 -22 Z', c, c2, 'M4 -24 H30 V26 H0 Q14 0 4 -24 Z', 3.5), x, y, s, r)
def petals(*p, c=ROSE, c2=ROSE2): return ''.join(petal(x, y, .5 + (i % 3)*.25, i*67, c, c2) for i, (x, y) in enumerate(p))
def drop(x, y, s=1, r=0, c=RED, c2=RED2, c3=RED3): return G(cel('M0 -46 C18 -14 32 4 28 22 C24 42 -24 42 -28 22 C-32 4 -18 -14 0 -46 Z', c, c2, 'M8 -40 Q34 20 -26 24 L-20 50 H40 V-20 Z', 5, P('M-16 12 Q-18 22 -8 28 Q-12 18 -8 8 Z', c3)), x, y, s, r)
def drops(*p): return ''.join(drop(x, y, .4 + (i % 3)*.18, (i*31) % 50 - 25) for i, (x, y) in enumerate(p))
def slash(d, w=20, c=RED3, c2=BONE, ink=True): return (L(d, INK, w+9, 'stroke-linecap="round"') if ink else '') + L(d, c, w, 'stroke-linecap="round"') + L(d, c2, w*.4, 'stroke-linecap="round"')
def arc(x, y, R, r0, a0, a1, c=RED3, c2=BONE, ink=INK, off=.24):
    """月牙形刀光：两头尖。角度制，顺时针。"""
    p = lambda q, a: (x + q*math.cos(math.radians(a)), y + q*math.sin(math.radians(a))); n = 24
    def shape(R, r0, a0, a1): o = [p(R, a0 + (a1-a0)*i/n) for i in range(n+1)]; k = [p(R - (R-r0)*math.sin(math.pi*i/n), a0 + (a1-a0)*i/n) for i in range(n+1)]; return poly(o + k[::-1])
    return P(shape(R, r0, a0, a1), c, ink, 6) + P(shape(R - (R-r0)*.06, R - (R-r0)*.5, a0 + (a1-a0)*.12, a1 - (a1-a0)*.12), c2)
def spark(x, y, s=1, c=BONE, r=0, ink=None): return G(P('M0 -30 Q3 -3 30 0 Q3 3 0 30 Q-3 3 -30 0 Q-3 -3 0 -30 Z', c, ink, 4 if ink else 0), x, y, s, r)
def burst(x, y, R, r0, n, c, ink=INK, seed=1, w=6):
    q = random.Random(seed); return P(poly([(x + (k := (R if i % 2 == 0 else r0) * q.uniform(.85, 1.12))*math.cos(math.pi*i/n), y + k*math.sin(math.pi*i/n)) for i in range(2*n)]), c, ink, w)
def shield(x, y, s=1, r=0, c=COAT, c2=COAT2, c3=COAT3, mark=''): return G(cel('M0 -96 Q40 -74 80 -72 V6 Q74 74 0 112 Q-74 74 -80 6 V-72 Q-40 -74 0 -96 Z', c3, c, 'M0 -100 H90 V120 H0 Z') + cel('M0 -70 Q30 -54 58 -52 V4 Q52 54 0 82 Q-52 54 -58 4 V-52 Q-30 -54 0 -70 Z', c, c2, 'M0 -100 H90 V120 H0 Z') + mark, x, y, s, r)
def foe(x, y, s=1, kind='blob', c='#6b4a8f', c2='#452c66', face='angry', flip=False, r=0):
    """三种小怪：blob 史莱姆、horn 带角壮汉、bird 笨鸟。y 是脚底。"""
    eyes = {'angry': C(-18, 0, 9, GOLD3, INK, 4) + C(18, 0, 9, GOLD3, INK, 4) + L('M-34 -14 L-8 -5 M34 -14 L8 -5', INK, 6), 'dead': L('M-26 -8 l14 14 M-12 -8 l-14 14 M12 -8 l14 14 M26 -8 l-14 14', INK, 6), 'scared': C(-18, 0, 13, BONE, INK, 4) + C(18, 0, 13, BONE, INK, 4) + C(-18, 0, 4) + C(18, 0, 4), 'calm': L('M-28 0 q9 8 18 0 M10 0 q9 8 18 0', INK, 5)}[face]
    m = {'angry': L('M-16 22 l8 -7 l8 7 l8 -7 l8 7', INK, 5), 'dead': P('M-6 18 h12 v16 q-6 6 -12 0 Z', RED3, INK, 4), 'scared': G(MOUTH['wobble'], 0, 22, 1.2), 'calm': L('M-8 20 h16', INK, 5)}[face]
    if kind == 'blob': b = cel('M-84 0 C-104 -50 -70 -110 0 -112 C70 -110 104 -50 84 0 Q0 14 -84 0 Z', c, c2, 'M-90 -20 Q0 0 96 -60 V20 H-90 Z', 5, P('M-56 -78 Q-34 -100 -12 -98 Q-38 -82 -50 -58 Z', '#ffffff', None, 0, 'opacity=".45"')) + G(eyes + m, 0, -58)
    elif kind == 'horn': b = cel('M-70 0 C-86 -80 -70 -150 0 -154 C70 -150 86 -80 70 0 Z', c, c2, 'M20 -160 H100 V10 H20 Q50 -80 20 -160 Z') + ''.join(G(cel('M-10 10 C-20 -20 -46 -30 -50 -60 C-16 -54 16 -30 20 6 Z', BONE, BONE2, 'M-20 -40 L24 10 H4 Z'), q*-44, -138, 1, 0, 1, q < 0) for q in (1, -1)) + G(eyes + m, 0, -96) + L('M-40 -30 Q0 -16 40 -30', c2, 5)
    else: b = cel('M-50 0 C-80 -60 -60 -160 0 -164 C44 -160 62 -110 54 -60 Q50 -20 40 0 Z', c, c2, 'M10 -170 H90 V10 H0 Q40 -80 10 -170 Z') + C(-24, -118, 20, BONE, INK, 5) + C(24, -122, 20, BONE, INK, 5) + C(-20, -116, 5) + C(20, -120, 5) + cel('M-16 -104 L46 -92 L-14 -78 Z', GOLD, GOLD2, 'M-20 -92 H50 V-70 H-20 Z') + L('M-6 -164 q-10 -30 -24 -30 M2 -164 q2 -30 16 -36', INK, 6)
    return G(b, x, y, s, r, 1, flip)
def letter(x, y, s=1, r=0, seal=True): return G(cel('M-90 -58 H90 V58 H-90 Z', BONE, BONE2, 'M-90 20 L0 -10 L90 20 V60 H-90 Z') + cel('M-90 -58 L0 22 L90 -58 Z', '#fffdf6', BONE2, 'M-90 -58 H90 V-50 H-90 Z') + (C(0, 14, 24, RED, INK, 5) + rose(0, 14, .28, 0, RED3, RED) if seal else ''), x, y, s, r)
def card(x, y, r=0, s=1, c=RED, c2=RED2, mark=''): return G(cel('M-40 -56 H40 V56 H-40 Z', BONE, BONE2, 'M20 -60 H50 V60 H-10 Z') + P('M-31 -47 H31 V47 H-31 Z', c, c2, 4) + mark, x, y, s, r)
def bone(x, y, s=1, r=0): return G(cel('M-46 -8 C-60 -26 -80 -10 -66 0 C-80 10 -60 26 -46 8 H46 C60 26 80 10 66 0 C80 -10 60 -26 46 -8 Z', BONE, BONE2, 'M-80 2 H80 V30 H-80 Z'), x, y, s, r)
def smoke(x, y, s=1, c='#e9e2f2', c2='#b9adcc', r=0): return G(cel('M-60 20 C-90 10 -80 -30 -46 -26 C-44 -60 10 -64 18 -34 C52 -52 84 -14 58 10 C50 36 10 30 0 22 C-14 38 -44 36 -60 20 Z', c, c2, 'M-80 8 Q0 24 80 -10 V50 H-80 Z'), x, y, s, r)
def note(x, y, s=1, r=0, c=GOLD): return G(L('M0 20 V-24 L26 -32 V10', INK, 11) + El(-8, 22, 12, 9, INK) + El(18, 12, 12, 9, INK) + L('M0 20 V-24 L26 -32 V10', c, 5) + El(-8, 22, 8, 5.5, c) + El(18, 12, 8, 5.5, c), x, y, s, r)
def sweat(x, y, s=1): return ''.join(G(P('M0 -16 C8 -2 10 6 0 10 C-10 6 -8 -2 0 -16 Z', '#8fd6ff', INK, 3.5), x + dx, y + dy, s, a) for dx, dy, a in ((-22*s, 4, -28), (0, -8, 0), (22*s, 4, 28)))
def shake(x, y, s=1, c=BONE): return G(L('M-90 -30 q-10 10 0 20 q10 10 0 20 M90 -30 q10 10 0 20 q-10 10 0 20', c, 6), x, y, s)

# ───────── 背景：每张牌自选一种画法和三种颜色 ─────────
W, HH = 500, 380
def rect(c): return f'<rect x="-10" y="-10" width="{W+20}" height="{HH+20}" fill="{c}"/>'
def grad(c1, c2, cx=.5, cy=.45, r=.75):
    i = uid(); return f'<radialGradient id="{i}" cx="{cx}" cy="{cy}" r="{r}"><stop offset="0" stop-color="{c1}"/><stop offset="1" stop-color="{c2}"/></radialGradient><rect x="-10" y="-10" width="{W+20}" height="{HH+20}" fill="url(#{i})"/>'
def vgrad(c1, c2): i = uid(); return f'<linearGradient id="{i}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{c1}"/><stop offset="1" stop-color="{c2}"/></linearGradient><rect x="-10" y="-10" width="{W+20}" height="{HH+20}" fill="url(#{i})"/>'
def rays(c1, c2, x=250, y=190, n=14, a0=0, seed=0):
    q = random.Random(seed); o = rect(c1)
    for i in range(n): a = 2*math.pi*i/n + a0; k = math.pi/n*(q.uniform(.6, 1.2) if seed else 1); o += P(poly([(x, y), (x + 800*math.cos(a), y + 800*math.sin(a)), (x + 800*math.cos(a+k), y + 800*math.sin(a+k))]), c2)
    return o
def speed(c1, c2, c3=None, ang=0, n=16, seed=1):
    """横向速度线，整体可旋转。"""
    q = random.Random(seed); b = ''
    for i in range(n): y = q.uniform(-420, 420); h = q.uniform(5, 34); x = q.uniform(-500, 100); w = q.uniform(260, 800); b += P(f'M{x:.0f} {y:.0f} L{x+w:.0f} {y+h/2:.0f} L{x:.0f} {y+h:.0f} Z' if q.random() < .5 else f'M{x+w:.0f} {y:.0f} L{x:.0f} {y+h/2:.0f} L{x+w:.0f} {y+h:.0f} Z', c3 if c3 and i % 4 == 0 else c2)
    return rect(c1) + G(b, 250, 190, 1, ang)
def swoosh(c1, c2, c3, seed=1):
    """大块弧形布纹。"""
    q = random.Random(seed); o = rect(c1)
    for i in range(6): x, y = q.choice([(-60, q.uniform(0, 380)), (560, q.uniform(0, 380)), (q.uniform(0, 500), -60), (q.uniform(0, 500), 440)]); a, b, c, d = (q.uniform(40, 460) for _ in range(4)); e = q.uniform(50, 120); o += P(f'M{x:.0f} {y:.0f} Q{a:.0f} {b*.8:.0f} {500-x*.8:.0f} {380-y+e:.0f} L{500-x*.8+e:.0f} {380-y:.0f} Q{a+e:.0f} {b*.8-e*.6:.0f} {x+e:.0f} {y-e*.4:.0f} Z', c2 if i % 3 else c3)
    return o
def swirl(c1, c2, x=250, y=190, n=7, turn=1.5):
    o = rect(c1)
    for i in range(n):
        a = 2*math.pi*i/n; f = lambda t, d: (x + (12 + 460*t)*math.cos(a + d + turn*t), y + (12 + 460*t)*math.sin(a + d + turn*t)); k = [f(j/12, 0) for j in range(13)] + [f(j/12, math.pi/n) for j in range(12, -1, -1)]; o += P(poly(k), c2)
    return o
def spot(c1, c2, x=250, top=80, bot=230): return rect(c1) + P(f'M{x-top/2} -10 H{x+top/2} L{x+bot} 390 H{x-bot} Z', c2)
def dots(c, seed=1, n=26, r=(3, 12)): q = random.Random(seed); return ''.join(C(q.uniform(0, 500), q.uniform(0, 380), q.uniform(*r), c) for _ in range(n))
def floor(y, c, line=True): return P(f'M-10 {y} H510 V390 H-10 Z', c) + (L(f'M-10 {y} H510', INK, 5) if line else '')
def moon(x, y, r, c='#fff3d6', c2='#ffd9a0', h=1): return C(x, y, r*1.5, c, o=.18*h) + C(x, y, r*1.22, c, o=.25*h) + C(x, y, r, c) + C(x - r*.3, y - r*.2, r*.18, c2) + C(x + r*.35, y + r*.3, r*.12, c2)
def flood(y, c=RED, c2=RED2, c3=RED3, amp=16, seed=0): return cel(f'M-20 {y} ' + ''.join(f'q32 {-amp*2} 65 0 t65 0 ' for _ in range(4)) + 'V400 H-20 Z', c, c2, f'M-20 {y+50} ' + ''.join(f'q32 {-amp} 65 0 t65 0 ' for _ in range(4)) + 'V400 H-20 Z', 5, L(f'M20 {y+26} q30 -18 60 0 M200 {y+34} q30 -16 60 0 M380 {y+24} q30 -18 60 0', c3, 6))
DEFS = '<filter id="shade" color-interpolation-filters="sRGB"><feColorMatrix values=".5 0 0 0 0 0 .38 0 0 0 0 0 .55 0 .04 0 0 0 1 0"/></filter><filter id="black" color-interpolation-filters="sRGB"><feColorMatrix values="0 0 0 0 .07 0 0 0 0 .03 0 0 0 0 .08 0 0 0 1 0"/></filter>'
def dark(b, k='shade'): return f'<g filter="url(#{k})">{b}</g>'
def svg(b, w=500, h=380, box=None): return f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="{box or f"0 0 {w} {h}"}"><defs>{DEFS}</defs><g stroke-linecap="round" stroke-linejoin="round">{b}</g></svg>'
