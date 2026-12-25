"""把牌面拼成总览图，按手牌里的大小检查。用法: sheet.py 输出目录"""
import base64, os, subprocess, sys
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); import loc
I = H + '/../godot/Entelechia/images'; o = sys.argv[1]; os.makedirs(o, exist_ok=True)
def sheet(name, items, cw, ch, cols):
    s = ''
    for i, (p, t) in enumerate(items):
        x, y = i % cols * cw, i // cols * (ch + 22)
        s += f'<image x="{x+3}" y="{y}" width="{cw-6}" height="{ch}" xlink:href="data:image/png;base64,{base64.b64encode(open(p,"rb").read()).decode()}"/><text x="{x+cw/2}" y="{y+ch+16}" font-size="14" text-anchor="middle" fill="white" font-family="Noto Sans CJK SC">{t}</text>'
    h = (len(items) + cols - 1) // cols * (ch + 22)
    subprocess.run(['rsvg-convert', '--unlimited', '-o', f'{o}/{name}.png'], input=f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{cw*cols}" height="{h}"><rect width="100%" height="100%" fill="#222"/>{s}</svg>'.encode(), check=True)
c = [(f'{I}/cards/{k}.png', v) for k, v in loc.CARD_NAMES.items()]
for n in range(0, len(c), 32): sheet(f'cards{n//32}', c[n:n+32], 240, 182, 8)
sheet('icons', [(f'{I}/{d}/{f}', f[:-4][:16]) for d in ('powers', 'relics', 'potions', 'ui', 'character') for f in sorted(os.listdir(f'{I}/{d}')) if f.endswith('.png')], 128, 118, 13)
