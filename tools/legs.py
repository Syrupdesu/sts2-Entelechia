"""从本机的明日方舟里取出隐德来希默认皮肤三技能的机械足，生成 assets/legs.{skel,atlas,png}。
用法: GODOT=<Godot 4 可执行文件> python tools/legs.py <方舟 chararts 里的 char_4010_etlchi.ab>
只读 .ab；图片著作权归鹰角，仅限本机自用，不进源码仓库。需要 ffmpeg。"""
import os, re, struct, subprocess, sys, tempfile, zlib
from pathlib import Path
sys.dont_write_bytecode = True
from unab import unpack
OUT = Path(__file__).resolve().parent.parent / 'assets'; OUT.mkdir(exist_ok=True)
files = dict(unpack(sys.argv[1])); x = next(v for k, v in files.items() if not k.endswith('.resS')); res = next(v for k, v in files.items() if k.endswith('.resS'))
W, UP, PAD = 488, 4, 2   # 正面图集边长；放大倍数；块与块的间隔（原图像素）

def ff(args, data): return subprocess.run(['ffmpeg', '-v', 'error', *args], input=data, stdout=subprocess.PIPE, check=True).stdout
def text(at): n = struct.unpack('<I', x[at - 4:at])[0]; return x[at:at + n]

m = re.search(rb'\nchar_4010_etlchi\.png\nsize: %d,%d\n' % (W, W), x); atlas = text(m.start()).decode()
# 正面的骨骼：名字相同的有正反两份，正面的带机械足和脸
for m in re.finditer(rb'char_4010_etlchi\.skel', x):
    if x[m.start() - 4:m.start()] != struct.pack('<I', 21): continue
    skel = text((m.end() + 3 & ~3) + 4)
    if b'F_Face' in skel: break
else: raise SystemExit('找不到正面骨骼')
# 贴图：488 见方、DXT5，数据在 .resS 里
for m in re.finditer(rb'archive:/', x):
    off, n = struct.unpack('<QI', x[m.start() - 16:m.start() - 4])
    if struct.pack('<7i', 4, 0, W, W, n, 0, 12) in x[m.start() - 300:m.start()]: raw = res[off:off + n]; break
else: raise SystemExit('找不到贴图')
with tempfile.TemporaryDirectory() as t:
    Path(t, 'in').write_bytes(raw)
    Path(t, 'd.gd').write_text(f'''extends SceneTree
func _init():
\tvar i = Image.create_from_data({W}, {W}, false, Image.FORMAT_DXT5, FileAccess.get_file_as_bytes("{t}/in"))
\ti.decompress(); i.convert(Image.FORMAT_RGBA8); i.flip_y()
\tFileAccess.open("{t}/out", FileAccess.WRITE).store_buffer(i.get_data()); quit()
''')
    subprocess.run([os.environ['GODOT'], '--headless', '--path', t, '-s', t + '/d.gd'], check=True, stdout=subprocess.DEVNULL, timeout=60); px = Path(t, 'out').read_bytes()

regions = {}; cur = None
for l in atlas.split('\n'):
    if l and not l.startswith(' ') and ':' not in l and not l.endswith('.png'): cur = regions[l.strip()] = {}
    elif cur is not None and l.startswith('  '): k, v = l.strip().split(':'); cur[k] = v.strip()
two = lambda s: [int(v) for v in s.split(',')]
legs = {k: r for k, r in regions.items() if k.startswith('C_Wing')}
# 按高度排架子，拼一张小图
boxes = []
for k, r in legs.items():
    w, h = two(r['size']); boxes.append((k, *two(r['xy']), *((h, w) if r['rotate'] == 'true' else (w, h))))
boxes.sort(key=lambda b: -b[4]); TW = 176; px_, py_, row, at = PAD, PAD, 0, {}
for k, _, _, w, h in boxes:
    if px_ + w + PAD > TW: px_ = PAD; py_ += row + PAD * 2; row = 0
    at[k] = (px_, py_); px_ += w + PAD * 2; row = max(row, h)
TH = py_ + row + PAD; small = bytearray(TW * TH * 4)
for k, sx, sy, w, h in boxes:
    dx, dy = at[k]
    for y in range(h): small[((dy + y) * TW + dx) * 4:((dy + y) * TW + dx + w) * 4] = px[((sy + y) * W + sx) * 4:((sy + y) * W + sx + w) * 4]
# xBR 把斜边的锯齿顺平。颜色预乘透明度后再放大，边缘才不会发灰；颜色和透明度分开算
src = ['-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', f'{TW}x{TH}', '-i', '-']
col = ff(src + ['-vf', f'format=gbrap,premultiply=inplace=1,format=bgr0,xbr={UP},format=rgb24', '-f', 'rawvideo', '-'], small)
al = ff(src + ['-vf', f'format=rgba,alphaextract,format=bgr0,xbr={UP},format=gray', '-f', 'rawvideo', '-'], small)
big = bytearray(len(al) * 4)
for i, v in enumerate(al):
    if v: big[i * 4:i * 4 + 4] = bytes(min(255, col[i * 3 + c] * 255 // v) for c in range(3)) + bytes([v])
BW, BH = TW * UP, TH * UP; c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
(OUT / 'legs.png').write_bytes(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', BW, BH, 8, 6, 0, 0, 0)) + c(b'IDAT', zlib.compress(b''.join(b'\0' + big[i * BW * 4:(i + 1) * BW * 4] for i in range(BH)), 9)) + c(b'IEND', b''))
mul = lambda v: ', '.join(str(q * UP) for q in v); out = ['', 'legs.png', f'size: {BW},{BH}', 'format: RGBA8888', 'filter: Linear,Linear', 'repeat: none']
for k, r in legs.items(): out += [k, f"  rotate: {r['rotate']}", '  xy: ' + mul(at[k]), '  size: ' + mul(two(r['size'])), '  orig: ' + mul(two(r['orig'])), '  offset: ' + mul(two(r['offset'])), '  index: -1']
(OUT / 'legs.atlas').write_text('\n'.join(out) + '\n'); (OUT / 'legs.skel').write_bytes(skel)
print(f'{len(legs)} 块，{BW}x{BH}，骨骼 {len(skel)} 字节')
