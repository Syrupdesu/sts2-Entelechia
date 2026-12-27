#!/usr/bin/env python3
"""牌面来自 scenes.py，图标用 sketches.py 的图形，全部输出（需要 rsvg-convert）。"""
import glob, os, random, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import loc
from sketches import *
OUT = os.path.join(HERE, '..', 'godot', 'Entelechia', 'images')
import chibi as Q, scenes
SRC = ''.join(open(f).read() for f in glob.glob(f'{HERE}/../src/Cards/*.cs'))
jobs = []
def out(name, svg, w): jobs.append((name, svg, w))
def defs(): return ('<defs>' + ''.join(f'<radialGradient id="g_{n}"><stop offset="0" stop-color="{c}" stop-opacity=".95"/><stop offset=".45" stop-color="{c}" stop-opacity=".35"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient>' for n, c in (('gold', '#ffd98a'), ('rose', '#ff9fb0')))
    + '<radialGradient id="v" r=".75"><stop offset=".55" stop-color="#12060c" stop-opacity="0"/><stop offset="1" stop-color="#12060c" stop-opacity=".6"/></radialGradient></defs>')
for cls in loc.CARD_NAMES:
    ancient = 'CardRarity.Ancient' in re.split(r'\n}', SRC[SRC.index(f'sealed class {cls} '):], maxsplit=1)[0]
    out(f'cards/{cls}', Q.svg(scenes.S[cls] + f'<rect y="545" width="606" height="307" fill="{DARK}" opacity=".78"/>', 606, 852) if ancient else Q.svg(scenes.S[cls]), 606 if ancient else 1000)

# ─── 图标：128×128 ───
def ico(b): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128">{defs()}<defs>{Q.DEFS}</defs><g stroke-linecap="round" stroke-linejoin="round">{b}</g></svg>'
def badge(b, bg=DARK): return ico(P('M64 6 L108 28 L122 72 L94 116 H34 L6 72 L20 28 Z', bg, INK, 7) + P('M64 15 L101 34 L112 71 L89 108 H39 L16 71 L27 34 Z', None, ROSE, 2.5) + b)
def mini(x=64, y=64, **k): return x, y
AMBER, NIGHT, WINE = '#8a4a2c', DUSK, '#7a1730'
POWERS = dict(
    BloodTracePower=ico(drop(64, 74, 1.75)), ReadyScythePower=badge(scythe(52, 72, .38, 10), WINE), 
    WhettedPower=badge(crescent(62, 72, .33, -20) + drop(84, 92, .4), WINE), WhirlingScythesPower=badge(''.join(G(scythe(0, -14, .24, 60), 64, 66, 1, a) for a in (0, 120, 240)), WINE),
    DeeperTheDancePower=badge(Q.lady(64, 66, .3, 10, H=dict(eyes='happy', mouth='open'), la=((-34, 16), (-84, 10), (-120, -30)), ra=((34, 16), (84, -10), (110, -60)), lh='open', rh='open'), WINE), CandleMakerPower=badge(candle(64, 108, 44, 22, None) + flame(64, 54, .8), AMBER), CandleWaxPower=badge(candle(46, 92, 28, 24, None) + flame(46, 54, .8) + drop(84, 88, .7, ROSE), AMBER),
    EverburningLightPower=badge(glow(64, 64, 54) + flame(64, 84, 1.3), AMBER), MissCandlerPower=badge(Q.head(64, 84, .42, hat=False) + Q.candle(64, 54, 14, 12, fl=.55), AMBER) , UsedToGoodbyesPower=badge(hand(64, 74, .48, 12), NIGHT),
    WhereRosesBloomPower=badge(rose(64, 66, .75), NIGHT), MemoriesAreRealPower=badge(R(34, 32, 60, 68, GOLD, 4, INK, 4) + R(42, 40, 44, 52, NIGHT, 2, INK, 3) + rose(64, 66, .32), NIGHT),
    BloodOnCreditPower=badge(R(38, 30, 52, 70, BONE, 3, INK, 4) + L('M47 44 H80 M47 56 H72', '#a58a8e', 4) + drop(68, 80, .5), WINE), SheIsTheRiverPower=badge(L('M22 56 q21 -20 42 0 t42 0', RED, 11) + L('M22 78 q21 -20 42 0 t42 0', ROSE, 9), INK),
    BloodMemoryPower=badge(drop(64, 72, 1.3) + C(64, 74, 9, BONE), WINE), RoseColoredTalesPower=badge(book(64, 78, .36) + rose(64, 46, .3), WINE), GoodbyesMatterPower=badge(hand(56, 78, .42, 10) + petal(90, 44, .6, 30), WINE),
    GoodbyesDrawPower=badge(card(54, 66, -10, .7, RED) + petal(92, 50, .7, 30), WINE), PayInBloodPower=badge(ring(64, 64, 28, GOLD, 9) + drop(64, 70, .8), WINE), MechanicalLegsPower=badge(leg(50, 26, 30, 64, 52, 100, 8) + leg(78, 26, 98, 64, 76, 100, 8), '#4c3049'),
    ScytheLaidDownPower=badge(scythe(64, 72, .36, 92) + L('M34 34 L94 98', RED, 8), '#4c3049'), SixLeggedFormPower=badge(legs(64, 56, .23) + C(64, 56, 15, RED, INK, 4), '#4c3049'),
    FinePlanningPower=badge(R(30, 36, 68, 54, '#c9a98f', 3, INK, 4) + L('M40 50 q14 16 26 4 t22 16', RED, 4, 'stroke-dasharray="6 5"'), '#4c3049'), StepsInBloomPower=badge(rose(64, 78, .62) + L('M34 36 Q50 22 64 34 T94 32', BONE, 6), WINE),
    ValleyOfRosesPower=badge(rose(44, 78, .42) + rose(84, 78, .42) + rose(64, 48, .5), WINE), DanceTogetherPower=badge(Q.head(42, 72, .3, -8, eyes='happy') + Q.dark(Q.head(88, 72, .3, 8, eyes='happy', hat=False)), WINE), HauntingScythePower=badge(scythe(44, 72, .34, -20, True, RED) + scythe(84, 72, .34, 20, False, RED), NIGHT))
for n, s in POWERS.items(): out('powers/' + n, s, 128)
def item(name, b):
    out(name, ico(b), 128)
    w = re.sub(r'url\(#g_\w+\)', 'none', b); w = re.sub(r'fill="(?!none)[^"]*"', 'fill="white"', w); w = re.sub(r'stroke="[^"]*"', 'stroke="white"', w)
    w = re.sub(r'stroke-width="([\d.]+)"', lambda m: f'stroke-width="{float(m[1]) + 5}"', w); out(name + '_outline', ico(w), 128)
def chain(b): return L('M14 12 Q20 82 64 90 Q108 82 114 12', INK, 11) + L('M14 12 Q20 82 64 90 Q108 82 114 12', STEEL, 5, 'stroke-dasharray="7 5"') + b
for n, b in dict(
    BareSilverChain=chain(ring(64, 98, 11, STEEL, 5)), BloodCrystalChain=chain(P('M64 72 L84 92 L64 124 L44 92 Z', RED, INK, 5) + P('M64 78 L64 118 L50 93 Z', ROSE)),
    DroneWingBrooch=P('M12 78 Q40 20 118 26 Q104 78 50 90 Z', STEEL, INK, 6) + L('M30 74 Q60 44 106 34 M44 80 Q70 66 96 56', INK, 4) + C(36, 88, 17, RED, INK, 6),
    OldCandleSnuffer=G(L('M-50 40 L30 -20 M-50 -26 L30 30', INK, 14) + L('M-50 40 L30 -20 M-50 -26 L30 30', GOLD, 7) + ring(-46, 44, 0, GOLD, 4), 66, 60) + ring(18, 100, 11, GOLD, 5) + ring(18, 32, 11, GOLD, 5) + R(88, 28, 28, 56, '#7c4a2a', 5, INK, 5),
    BrokenRing=L('M50 24 A44 44 0 1 0 100 48', INK, 21) + L('M50 24 A44 44 0 1 0 100 48', GOLD, 11) + P('M76 10 L92 26 L78 40 L64 24 Z', RED, INK, 5),
    GaulishRoseCandle=candle(64, 122, 56, 40, None) + flame(64, 56, .9) + rose(64, 98, .32), BloodVial=vial(64, 68, .68, 18),
    SafehouseKey=ring(40, 38, 21, GOLD, 9) + L('M56 54 L108 106 M90 88 L104 74 M102 100 L114 88', INK, 17) + L('M56 54 L108 106 M90 88 L104 74 M102 100 L114 88', GOLD, 8),
    TornContract=P('M26 10 H98 L102 70 L90 78 L98 92 L84 118 L68 108 L52 120 L40 106 L26 112 Z', BONE, INK, 6) + L('M40 32 H84 M40 48 H84 M40 64 H70', '#a58a8e', 5) + C(76, 88, 12, RED, INK, 4)).items(): item('relics/' + n, b)
def bottle(c, b): return P('M50 26 H78 V44 Q112 58 110 88 Q106 120 64 120 Q22 120 18 88 Q16 58 50 44 Z', BONE, INK, 6) + P('M28 74 Q64 62 100 74 Q108 112 64 112 Q20 112 28 74 Z', c) + R(46, 8, 36, 20, '#5b2a35', 5, INK, 5) + b
for n, b in dict(CrystalBottle=bottle(RED, P('M64 66 L80 86 L64 108 L48 86 Z', ROSE, INK, 4)), HandfulOfFlames=bottle('#c9742f', flame(64, 104, .85)), UnsentLetter=bottle(DUSK, letter(64, 88, .32, -8))).items(): item('potions/' + n, b)

# ─── 能量、头像 ───
hexa = lambda r, f, s=None, w=0: P('M' + ' L'.join(f'{64+r*math.sin(a*math.pi/3):.1f} {64-r*math.cos(a*math.pi/3):.1f}' for a in range(6)) + ' Z', f, s, w)
# BaseLib 先画旋转层(2、3)再画第 1 层，所以底盘并进第 2 层，第 1 层留空
out('ui/energy_1', ico(''), 256)
out('ui/energy_2', ico(C(64, 64, 59, INK) + C(64, 64, 52, DARK) + ''.join(G(P('M0 0 C-30 -12 -24 -48 0 -48 C24 -48 30 -12 0 0 Z', RED, INK, 2.5), 64, 64, 1, a) for a in range(0, 360, 60))), 256)
out('ui/energy_3', ico(''.join(G(P('M0 0 C-20 -8 -16 -32 0 -32 C16 -32 20 -8 0 0 Z', '#d23a55', INK, 2), 64, 64, 1, a + 30) for a in range(0, 360, 60))), 256)
out('ui/energy_4', ico(C(64, 64, 25, DARK, o=.6)), 256)
out('ui/energy_5', ico(C(64, 64, 53, None, GOLD, 2.5)), 256)
out('ui/energy_big', ico(C(64, 64, 58, DARK, INK, 7) + rose(64, 64, .82)), 128); out('ui/energy_text', ico(C(64, 64, 58, RED, INK, 10) + drop(64, 72, 1.3, BONE)), 24)
face = Q.head(64, 78, .56)
out('character/icon', ico('<clipPath id="k"><circle cx="64" cy="64" r="54"/></clipPath>' + C(64, 64, 57, RED, INK, 7) + f'<g clip-path="url(#k)">{face}</g>'), 128)
out('character/icon_outline', ico(C(64, 64, 62, 'white')), 128)
out('character/map_marker', ico(C(64, 64, 57, RED, INK, 7) + rose(64, 64, .8, BONE)), 128)
sel = Q.G(Q.rays('#b3142f', '#d9304a', 250, 190, 16, .1), -60, 0) + Q.scythe(262, 200, 1, 16) + Q.head(180, 236, 1.5, -4, eyes='half', mouth='smirk')
for n, x in (('select', ''), ('select_locked', '<rect width="380" height="380" fill="#000" opacity=".6"/>')):
    out('character/' + n, f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 380 380">{defs()}<g stroke-linecap="round" stroke-linejoin="round">{sel}</g>{x}</svg>', 256)

# 选角大图：花窗、血河、玫瑰，右侧放小人。两种外观各一张，方舟小人由 tools/model.sh 烘焙
big = os.path.join(HERE, '..', 'assets', 'select_model.png')
# 游戏把这张图放大约 1.47 倍，1920x1080 的画面只看得到中间一块；下面的 view 就是那一块，里面按屏幕坐标画
view = 'translate(353 185) scale(.68)'
body = (Q.G(Q.vgrad('#2a1040', '#e0566a'), 0, 0, 3.84, sy=2.85) + f'<g transform="{view}">' + Q.C(1500, 400, 420, '#ffd9a0', o=.18) + Q.C(1500, 400, 300, '#ffe6c0')
        + Q.G(scenes.skyline(0, '#5a2050', 8), -600, 640, 5.4, sy=3) + Q.G(scenes.skyline(0, '#3a1238', 4), -600, 760, 5.4, sy=3.2) + Q.G(Q.flood(0, Q.RED, Q.RED2, Q.RED3, 14), -600, 860, 5.8, sy=3)
        + ''.join(Q.rose(x, y, k, 0, *c) for x, y, k, c in [(1320, 940, 1.2, (Q.ROSE, Q.ROSE2, Q.BONE)), (1430, 960, 1.6, ()), (1720, 955, 1.5, ()), (1840, 930, 1.1, (Q.ROSE, Q.ROSE2, Q.BONE))])
        + Q.petals((1050, 200), (1130, 420), (1850, 180), (1000, 640), (300, 200), (520, 760), (120, 520)) + '</g>')
def select(fig):
    return f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 1920 1080">{defs()}<g stroke-linecap="round" stroke-linejoin="round">{body}</g><g transform="{view}">' + fig + f'</g><rect width="1920" height="1080" fill="url(#v)" opacity=".7"/></svg>'
wink = dict(eyes='open', look2='happy', mouth='open', blush=True, turn=.3, hair=.25)
out('character/select_bg_chibi', select(Q.lady(1545, 520, 1.78, 0, back=Q.scythe(-98, -16, 1.06, -9), H=wink, hr=3, wind=.25, la=((-34, 16), (-66, 36), (-84, 66)), ra=((34, 16), (74, 40), (100, 4)), arms='front', rh='open', rhr=-40, front=Q.bat(138, -34, .5, 4, eyes='happy'))), 2560)
if os.path.exists(big):
    import base64, struct
    d = open(big, 'rb').read(); mw, mh = (v / 2 for v in struct.unpack('>II', d[16:24]))  # 按两倍大小烘焙
    out('character/select_bg', select(f'<image x="{1560 - mw / 2}" y="{900 - mh}" width="{mw}" height="{mh}" xlink:href="data:image/png;base64,{base64.b64encode(d).decode()}"/>'), 3840)

def run(j):
    name, svg, w = j; path = f'{OUT}/{name}.png'; os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run(['rsvg-convert', '--unlimited', '-w', str(w), '-o', path], input=svg.encode(), check=True)
if __name__ == '__main__':
    import parts; parts.main()
    with ThreadPoolExecutor(7) as ex: list(ex.map(run, jobs))
    print(len(jobs), 'images')
