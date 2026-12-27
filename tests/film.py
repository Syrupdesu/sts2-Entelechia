"""把一段录像里每张牌的过程排成一行小图，方便逐张检查。
用法: python tests/film.py 段目录 输出.png [裁剪 x,y,w,h] [从第几帧] [间隔] [几格] [只看哪些牌,逗号分开]"""
import re, subprocess, sys
from PIL import Image, ImageDraw
d, out = sys.argv[1:3]; crop = [int(v) for v in (sys.argv[3] if len(sys.argv) > 3 else '100,150,1000,760').split(',')]; first, step, n = (int(sys.argv[i]) if len(sys.argv) > i else v for i, v in ((4, 6), (5, 7), (6, 9)))
only = sys.argv[7].split(',') if len(sys.argv) > 7 else None
log = open(d + '/godot.log', errors='ignore').read(); rows = []
for f, name in re.findall(r'\[FX\] (\d+) begin (\w+)', log):
    if only and name not in only: continue
    # 从动画真正开始的地方算：打出那一刻记了 play
    m = re.search(rf'\[FX\] (\d+) start {name}\b', log); rows.append((name, int(m[1] if m else f)))
W = 300; H = int(W * crop[3] / crop[2]); im = Image.new('RGB', (W * n, (H + 14) * len(rows))); dr = ImageDraw.Draw(im)
jobs = [(i, r, subprocess.Popen(['ffmpeg', '-v', 'error', '-ss', str((r[1] + first) / 60), '-i', d + '/raw.avi', '-vf', f"select='not(mod(n,{step}))',crop={crop[2]}:{crop[3]}:{crop[0]}:{crop[1]},scale={W}:{H}", '-fps_mode', 'passthrough', '-frames:v', str(n), '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)) for i, r in enumerate(rows)]
for i, (name, f), j in jobs:
    raw = j.stdout.read(); dr.text((4, i * (H + 14)), f'{name} @{f}', fill='white')
    for k in range(len(raw) // (W * H * 3)): im.paste(Image.frombytes('RGB', (W, H), raw[k * W * H * 3:(k + 1) * W * H * 3]), (k * W, i * (H + 14) + 14))
im.save(out)
