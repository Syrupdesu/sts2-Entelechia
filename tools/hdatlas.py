"""用基建小人的两倍图集给战斗小人换高清零件，拼出 assets/spine/model.png + model.atlas。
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
# 基建没有的零件（武器、光效）从原图集放大两倍。原图集整张放大，坐标直接乘 2。预乘透明度再放大，边缘才不会发灰
L = 452; src = ['-i', S + '/char_4010_etlchi_winter_5.png']; big = f'xbr=4,scale={L*2}:{L*2}:flags=area'   # xBR 把斜边的锯齿顺平；颜色和透明度分开放大
col = ff(src + ['-vf', f'format=gbrap,premultiply=inplace=1,format=bgr0,{big},format=rgb24', '-f', 'rawvideo', '-']); al = ff(src + ['-vf', f'format=rgba,alphaextract,format=bgr0,{big},format=gray', '-f', 'rawvideo', '-'])
b = bytearray(L * L * 16)
for i, v in enumerate(al):
    if v: b[i * 4:i * 4 + 4] = bytes(min(255, col[i * 3 + k] * 255 // v) for k in range(3)) + bytes([v])
TW, TH = W + 4 + L * 2, L * 2; o = bytearray(TW * TH * 4)
for y in range(W): o[y * TW * 4:(y * TW + W) * 4] = a[y * W * 4:(y + 1) * W * 4]
for y in range(L * 2): o[(y * TW + W + 4) * 4:(y * TW + TW) * 4] = b[y * L * 8:(y + 1) * L * 8]
out = ['', 'model.png', f'size: {TW},{TH}', 'format: RGBA8888', 'filter: Linear,Linear', 'repeat: none']; new = 0
two = lambda v, dx=0: ', '.join(str(int(q) * 2 + (dx if i == 0 else 0)) for i, q in enumerate(v.split(',')))
for k, r in lo.items():
    if k in hd: q = hd[k]
    else: q = dict(rotate=r['rotate'], xy=two(r['xy'], W + 4), size=two(r['size']), orig=two(r['orig']), offset=two(r['offset'])); new += 1
    out += [k] + [f'  {f}: {q[f]}' for f in ('rotate', 'xy', 'size', 'orig', 'offset')] + ['  index: -1']
open(S + '/model.atlas', 'w').write('\n'.join(out) + '\n'); png(S + '/model.png', TW, TH, bytes(o)); print(f'高清 {len(lo) - new} 个，放大 {new} 个，{TW}x{TH}')
