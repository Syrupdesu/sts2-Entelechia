"""Q 版小人的零件图集：assets/chibi/parts.png + parts.txt（名字 图中x y 宽 高 原点x y）。动作在 src/Character/Chibi.cs。
每个零件都用卡面的画具画，原点就是它转动的关节；胳膊和腿画成横着的直条，游戏里再顺着关节弯。"""
import os, subprocess
import chibi
from chibi import *
K = 2       # 每单位几像素，4K 屏也够清楚
def body(eyes):
    """没有翅膀的蝙蝠，翅膀单独扇。"""
    keep, chibi.bat_wings = chibi.bat_wings, lambda w: ''; b = bat(0, 0, eyes=eyes); chibi.bat_wings = keep; return b
def rows():
    yield 'hair', (-150, -60, 150, 130), hair_back()
    yield 'ear_l', (-140, -45, -40, 45), ear(-1)
    yield 'ear_r', (40, -45, 140, 45), ear(1)
    yield 'face', (-80, -80, 80, 80), FACE + El(-46, 36, 11, 6, ROSE, o=.6) + El(48, 36, 11, 6, ROSE, o=.6)
    for k in ('open', 'happy', 'calm', 'shut', 'angry', 'half', 'glow'): yield 'eyes_' + k, (-62, -28, 66, 58), eye(-29, 14, k) + eye(31, 14, k)
    for k in ('smile', 'open', 'yell', 'wobble', 'smirk', 'o'): yield 'mouth_' + k, (-26, -20, 26, 40), MOUTH[k]
    yield 'bangs', (-95, -92, 95, 40), bangs()
    yield 'hat', (-125, -160, 125, -30), HATTED()
    yield 'coat', (-110, -4, 110, 165), coat_back()
    yield 'suit', (-50, -24, 50, 128), SUITED
    yield 'flap_l', (-100, -6, -12, 145), flap(-1)
    yield 'flap_r', (12, -6, 100, 145), flap(1)
    yield 'sleeve', (-6, -32, 98, 32), tube((0, 0), (45, 0), (90, 0), 15, 20, 25, COAT, COAT2, 1) + P('M81 -25 H90 V25 H81 Z', LINING, INK, 4)
    yield 'leg', (-6, -24, 92, 24), tube((0, 0), (41, 0), (83, 0), 15, 14, 12, SKIN, SKIN2, 1) + tube((0, 0), (41, 0), (83, 0), 16, 17, 16, BOOT, BOOT2, 1, a=.34)
    yield 'foot', (-22, -20, 48, 38), G(cel('M-13 -12 H13 L14 2 C28 4 40 10 40 20 L-14 20 Z', BOOT, BOOT2, 'M-14 8 H44 V24 H-14 Z') + P('M-15 18 H41 V25 H12 L8 21 L-2 21 L-2 32 H-15 Z', COAT2, INK, 4))
    for k in ('fist', 'open', 'point'): yield 'hand_' + k, (-20, -40, 62, 40), hand(0, 0, 0, 1, k)
    yield 'scythe', (-50, -230, 245, 200), scythe(0, 0)
    yield 'slash', (-260, -260, 260, 260), arc(0, 0, 235, 178, -84, 62, RED3, BONE)
    yield 'candle', (-28, -72, 28, 12), candle(0, 0, 50, 26, lit=False)
    yield 'flame', (-38, -70, 38, 38), flame(0, 0)
    yield 'bat', (-60, -80, 60, 68), body('open')
    yield 'bat_happy', (-60, -80, 60, 68), body('happy')
    yield 'wing', (10, -100, 150, 90), bat_wing(1)
    yield 'petal', (-28, -28, 30, 30), petal(0, 0)
    yield 'spark', (-32, -32, 32, 32), spark(0, 0, 1, GOLD3)
    yield 'drop', (-34, -52, 34, 44), drop(0, 0)
def main():
    here = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'chibi'); os.makedirs(here, exist_ok=True)
    W, pad = 1000, 3; x = y = pad; tall = 0; art_all, table = '', []
    for name, (x0, y0, x1, y1), art in sorted(rows(), key=lambda r: r[1][1] - r[1][3]):
        w, h = x1 - x0, y1 - y0
        if x + w + pad > W: x, y, tall = pad, y + tall + pad, 0
        art_all += f'<svg x="{x}" y="{y}" width="{w}" height="{h}" viewBox="{x0} {y0} {w} {h}">{art}</svg>'
        table.append(f'{name} {x*K} {y*K} {w*K} {h*K} {x0} {y0}'); x += w + pad; tall = max(tall, h)
    H = y + tall + pad
    subprocess.run(['rsvg-convert', '--unlimited', '-w', str(W*K), '-o', f'{here}/parts.png'], input=svg(art_all, W, H).encode(), check=True)
    open(f'{here}/parts.txt', 'w').write('\n'.join(table) + '\n'); print(f'小人零件 {len(table)} 个，{W*K}x{H*K}')
if __name__ == '__main__': main()
