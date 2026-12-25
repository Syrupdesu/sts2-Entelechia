"""快速看卡面：art_preview.py 输出.png [类名...]（不给就全部），每格 300×228。"""
import subprocess, sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scenes, chibi
from concurrent.futures import ThreadPoolExecutor
o, *n = sys.argv[1:]; n = n or list(scenes.S); page = [n[i:i+20] for i in range(0, len(n), 20)]
def go(a):
    i, p = a; b = ''.join(f'<svg x="{k%5*300}" y="{k//5*232}" width="296" height="228" viewBox="0 0 500 380">{scenes.S[c]}</svg>' for k, c in enumerate(p))
    subprocess.run(['rsvg-convert', '--unlimited', '-o', o.replace('.png', f'{i}.png')], input=chibi.svg(b, 1500, (len(p)+4)//5*232).replace('<svg ', f'<svg width="1500" height="{(len(p)+4)//5*232}" ', 1).encode(), check=True)
with ThreadPoolExecutor(4) as x: list(x.map(go, enumerate(page)))
