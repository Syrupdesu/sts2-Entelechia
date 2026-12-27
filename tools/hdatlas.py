"""用基建小人的两倍图集给战斗小人换高清零件，拼出 assets/spine/model.png + model.atlas，并取出基建小人的 build.skel + build.atlas。
用法: python3 -I tools/hdatlas.py <方舟 skinpack 里的 char_4010_etlchi.ab>   （只读该文件；图片仅限本机自用）"""
import sys, os, re, struct, subprocess, tempfile, zlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from unab import unpack
S = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'spine')
files = dict(unpack(sys.argv[1])); x = next(v for k, v in files.items() if not k.endswith('.resS')); res = next(v for k, v in files.items() if k.endswith('.resS'))
def png(path, w, h, rgba):
    c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + c(b'IDAT', zlib.compress(b''.join(b'\0' + rgba[i * w * 4:(i + 1) * w * 4] for i in range(h)), 9)) + c(b'IEND', b''))
def ff(args, data=None): return subprocess.run(['ffmpeg', '-v', 'error', *args], input=data, stdout=subprocess.PIPE, check=True).stdout
GD = os.environ['GODOT']
def bc7(w, h, d):
    """借 Godot 解 BC7。Unity 的贴图上下颠倒"""
    with tempfile.TemporaryDirectory() as t:
        open(t + '/in', 'wb').write(d); open(t + '/d.gd', 'w').write(f'''extends SceneTree
func _init():
\tvar i = Image.create_from_data({w}, {h}, false, Image.FORMAT_BPTC_RGBA, FileAccess.get_file_as_bytes("{t}/in"))
\ti.decompress(); i.convert(Image.FORMAT_RGBA8); i.flip_y()
\tFileAccess.open("{t}/out", FileAccess.WRITE).store_buffer(i.get_data()); quit()
''')
        subprocess.run([GD, '--headless', '--path', t, '-s', t + '/d.gd'], check=True, stdout=subprocess.DEVNULL, timeout=60); r = open(t + '/out', 'rb').read(); assert len(r) == w * h * 4; return r
def texture(name, size):
    for m in re.finditer(re.escape(name.encode()), x):
        if x[m.start() - 4:m.start()] != struct.pack('<I', len(name)): continue
        e = (m.end() + 3) & ~3; v = struct.unpack('<7i', x[e:e + 28])
        if v[2:4] == (size, size) and v[6] == 25:
            # 数据在 .resS 里：贴图对象结尾是 offset(u64) size(u32) path
            p = x.index(b'archive:/', e); off, n = struct.unpack('<QI', x[p - 16:p - 4]); assert n == v[4], (off, n, v[4]); return bc7(size, size, res[off:off + n])
    raise SystemExit('找不到贴图 ' + name)
def atlas(t):
    r = {}; cur = None
    for l in t.split('\n'):
        if l and not l.startswith(' ') and ':' not in l and not l.endswith('.png'): cur = r[l.strip()] = {}
        elif cur is not None and l.startswith('  '): k, v = l.strip().split(':'); cur[k] = v.strip()
    return r
m = re.search(rb'build_char_4010_etlchi_winter#5\.png\nsize: 708,708', x); s = m.start() - 1; n = struct.unpack('<I', x[s - 4:s])[0]
hd = atlas(x[s:s + n].decode()); lo = atlas(open(S + '/char_4010_etlchi_winter_5.atlas').read())
W = 708; a = texture('build_char_4010_etlchi_winter#5', W)
# 基建没有的零件从原图集放大。原图集整张放大，坐标直接乘倍数。预乘透明度再放大，边缘才不会发灰；颜色和透明度分开放大
L = 452; src = ['-i', S + '/char_4010_etlchi_winter_5.png']
COL, ALP = 'format=gbrap,premultiply=inplace=1,format=bgr0', 'format=rgba,alphaextract,format=bgr0'
def join(col, al):
    b = bytearray(len(al) * 4)
    for i, v in enumerate(al):
        if v: b[i * 4:i * 4 + 4] = bytes(min(255, col[i * 3 + k] * 255 // v) for k in range(3)) + bytes([v])
    return b
# 残影、光效这类本来就模糊的：xBR 放大两倍，把斜边的锯齿顺平
big = f'xbr=4,scale={L*2}:{L*2}:flags=area'
b = join(ff(src + ['-vf', f'{COL},{big},format=rgb24', '-f', 'rawvideo', '-']), ff(src + ['-vf', f'{ALP},{big},format=gray', '-f', 'rawvideo', '-']))
# 镰刀的实体零件：有 Real-ESRGAN 就放大四倍（waifu2x 会把锯齿也描出来，不适合这张图）
# 环境变量 REALESRGAN 指向 https://github.com/xinntao/Real-ESRGAN 发布页里的 realesrgan-ncnn-vulkan
SR = os.environ.get('REALESRGAN'); sharp = {}; Z = 4; SOLID = [f'F_Weapon_{c}' for c in 'ABCDEFGHIJKL']
if SR:
    with tempfile.TemporaryDirectory() as t:
        def up(vf, fmt):
            ff(['-y', *src, '-vf', vf + ',format=rgb24', t + '/i.png']); subprocess.run([SR, '-i', t + '/i.png', '-o', t + '/o.png', '-s', str(Z), '-n', 'realesr-animevideov3'], cwd=os.path.dirname(SR), check=True, stderr=subprocess.DEVNULL)
            return ff(['-i', t + '/o.png', '-vf', 'format=' + fmt, '-f', 'rawvideo', '-'])
        whole = join(up(COL, 'rgb24'), up(ALP, 'gray')); assert len(whole) == (L * Z) ** 2 * 4
    x0 = y0 = wide = 0; G = 4   # 竖着排成几列，零件之间留空
    for k in sorted(SOLID, key=lambda k: -int(lo[k]['size'].split(',')[lo[k]['rotate'] != 'true'])):
        w, h = (int(q) * Z for q in lo[k]['size'].split(',')); w, h = (h, w) if lo[k]['rotate'] == 'true' else (w, h)
        if y0 + h > L * 2: x0 += wide + G; y0 = wide = 0
        sharp[k] = (x0, y0, w, h); y0 += h + G; wide = max(wide, w)
    SW = x0 + wide
else: SW = 0; print('没有设置 REALESRGAN，镰刀用 xBR 放大')
X2, X3 = W + 4, W + 4 + L * 2 + 4; TW, TH = X3 + SW, L * 2; o = bytearray(TW * TH * 4)
def put(px, w, sx, sy, dx, dy, cw, ch):
    for y in range(ch): o[((dy + y) * TW + dx) * 4:((dy + y) * TW + dx + cw) * 4] = px[((sy + y) * w + sx) * 4:((sy + y) * w + sx + cw) * 4]
put(a, W, 0, 0, 0, 0, W, W); put(b, L * 2, 0, 0, X2, 0, L * 2, L * 2)
for k, (dx, dy, w, h) in sharp.items(): sx, sy = (int(q) * Z for q in lo[k]['xy'].split(',')); put(whole, L * Z, sx, sy, X3 + dx, dy, w, h)
FIELDS = ('rotate', 'xy', 'size', 'orig', 'offset')
def write(name, parts): open(f'{S}/{name}.atlas', 'w').write('\n'.join(['', 'model.png', f'size: {TW},{TH}', 'format: RGBA8888', 'filter: Linear,Linear', 'repeat: none'] + [l for k, q in parts.items() for l in [k] + [f'  {f}: {q[f]}' for f in FIELDS] + ['  index: -1']]) + '\n')
def times(v, n, dx=0): return ', '.join(str(int(q) * n + (dx if i == 0 else 0)) for i, q in enumerate(v.split(',')))
def part(k, r):
    if k in hd: return hd[k]
    n = Z if k in sharp else 2
    return dict(rotate=r['rotate'], xy=f'{X3 + sharp[k][0]}, {sharp[k][1]}' if k in sharp else times(r['xy'], 2, X2), **{f: times(r[f], n) for f in ('size', 'orig', 'offset')})
write('model', {k: part(k, r) for k, r in lo.items()}); write('build', hd); png(S + '/model.png', TW, TH, bytes(o))
# 基建小人的骨骼（火堆、商店用）
n = b'build_char_4010_etlchi_winter#5.skel'; e = next(m.end() for m in re.finditer(re.escape(n), x) if x[m.start() - 4:m.start()] == struct.pack('<I', len(n))); e = (e + 3) & ~3
q = struct.unpack('<I', x[e:e + 4])[0]; sk = x[e + 4:e + 4 + q]; assert b'3.8.' in sk[:60]; open(S + '/build.skel', 'wb').write(sk)
new = sum(k not in hd for k in lo); print(f'高清 {len(lo) - new} 个，放大两倍 {new - len(sharp)} 个，四倍 {len(sharp)} 个，{TW}x{TH}；基建零件 {len(hd)} 个')
