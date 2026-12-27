// 把 Spine 3.8 小人渲染成逐帧图。
// 用法: spinebake <名字(不含扩展名)> <输出目录> <像素倍率> <帧率> 输出名=动画[:起-止][+动画...] ...   输出 <输出名>.png 和 frames.txt
using System.Buffers.Binary;
using System.IO.Compression;
using Spine38;
if (args[0] == "chibi") { Sheet.Make(args); return; }
var sk = new Skeleton(File.ReadAllBytes(args[0] + ".skel"));
if (args.Length < 5) { Console.WriteLine($"叠加混合的槽 {string.Join(",", sk.Slots.Where(x => x.Blend != 0).Select(x => x.Name + x.Blend))}；裁剪附件 {sk.Atts.Values.Count(a => a.Type == 6)}"); foreach (var a in sk.Anims) Console.WriteLine($"{a.Name} {a.Duration:F2}s 事件 {string.Join(",", sk.Events.Where(e => e.Item1 == a.Name).Select(e => e.Item2.ToString("F2")))}"); return; }
var tex = Png.Read(args[0] + ".png"); var atlas = Region.Load(File.ReadLines(args[0] + ".atlas"));
float scale = float.Parse(args[2]), fps = float.Parse(args[3]); Directory.CreateDirectory(args[1]); var info = new List<string>();
foreach (var job in args[4..])
{
    var kv = job.Split('='); var tris = new List<List<Tri>>();
    foreach (var seg in kv[1].Split('+'))
    {
        var nm = seg.Split(':'); var anim = sk.Anims.First(a => a.Name == nm[0]); float t0 = 0, t1 = anim.Duration; if (nm.Length > 1) { var r = nm[1].Split('-'); t0 = float.Parse(r[0]); t1 = float.Parse(r[1]); }
        for (int i = 0, n = Math.Max(1, (int)MathF.Round((t1 - t0) * fps)); i < n; i++) { sk.Pose(anim, t0 + i / fps); tris.Add(Render.Collect(sk, atlas, tex.W, tex.H, scale)); }
    }
    // 每帧各自裁掉空白，再按行排进一张图。每帧记 x y 宽 高 与相对脚底原点的偏移
    var fr = new (byte[] Px, int W, int H, int DX, int DY)[tris.Count];
    Parallel.For(0, fr.Length, i =>
    {
        var t = tris[i]; int x0 = (int)MathF.Floor(t.Min(q => q.MinX)) - 1, y0 = (int)MathF.Floor(t.Min(q => q.MinY)) - 1, w = (int)MathF.Ceiling(t.Max(q => q.MaxX)) + 1 - x0, h = (int)MathF.Ceiling(t.Max(q => q.MaxY)) + 1 - y0; var b = new byte[w * h * 4]; Render.Draw(t, tex, b, w, 0, 0, w, h, x0, y0);
        int l = w, r = 0, u = h, d = 0; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (b[(y * w + x) * 4 + 3] > 3) { l = Math.Min(l, x); r = Math.Max(r, x); u = Math.Min(u, y); d = Math.Max(d, y); }
        l = Math.Max(0, l - 1); u = Math.Max(0, u - 1); r = Math.Min(w - 1, r + 1); d = Math.Min(h - 1, d + 1); int cw = r - l + 1, ch = d - u + 1; var c = new byte[cw * ch * 4]; for (int y = 0; y < ch; y++) Array.Copy(b, ((u + y) * w + l) * 4, c, y * cw * 4, cw * 4); fr[i] = (c, cw, ch, x0 + l, y0 + u);
    });
    const int Max = 2048; int px = 0, py = 0, row = 0, wide = 0; var at = new (int X, int Y)[fr.Length];
    foreach (var i in Enumerable.Range(0, fr.Length).OrderByDescending(i => fr[i].H)) { if (px + fr[i].W > Max) { px = 0; py += row + 2; row = 0; } at[i] = (px, py); px += fr[i].W + 2; row = Math.Max(row, fr[i].H); wide = Math.Max(wide, px); }
    int W = wide, H = py + row; var sheet = new byte[W * H * 4]; for (int i = 0; i < fr.Length; i++) for (int y = 0; y < fr[i].H; y++) Array.Copy(fr[i].Px, y * fr[i].W * 4, sheet, ((at[i].Y + y) * W + at[i].X) * 4, fr[i].W * 4);
    Png.Write($"{args[1]}/{kv[0]}.png", W, H, sheet); info.Add(kv[0] + ":" + string.Join(";", fr.Select((f, i) => $"{at[i].X},{at[i].Y},{f.W},{f.H},{f.DX},{f.DY}"))); Console.WriteLine($"{kv[0]} {fr.Length} 帧 {W}x{H}");
}
File.WriteAllLines(args[1] + "/frames.txt", info);

class Tri
{
    public float[] P = new float[6], T = new float[6], C; public float[] Clip; public int Blend;
    public float MinX => Math.Min(P[0], Math.Min(P[2], P[4])); public float MaxX => Math.Max(P[0], Math.Max(P[2], P[4])); public float MinY => Math.Min(P[1], Math.Min(P[3], P[5])); public float MaxY => Math.Max(P[1], Math.Max(P[3], P[5]));
}
static class Render
{
    public static List<Tri> Collect(Skeleton sk, Dictionary<string, Region> atlas, int tw, int th, float scale)
    {
        var o = new List<Tri>(); float[] clip = null; int end = -1;
        foreach (var i in sk.DrawOrder)
        {
            var s = sk.Slots[i]; var a = sk.Find(s, i);
            if (a is { Type: 6 }) { clip = sk.Points(s, a); for (int k = 0; k < clip.Length; k += 2) { clip[k] *= scale; clip[k + 1] *= -scale; } end = a.End; }
            else if (a is { Type: 0 or 2 } && s.Rgba[3] > .004f)
            {
                var reg = atlas[a.Path]; float[] pts, uv; int[] tri; var c = Skeleton.Rgba(a.Color); for (int k = 0; k < 4; k++) c[k] *= s.Rgba[k];
                (pts, uv, tri) = sk.Shape(s, a, reg);
                for (int k = 0; k < tri.Length; k += 3) { var t = new Tri { C = c, Clip = clip, Blend = s.Blend }; for (int j = 0; j < 3; j++) { int q = tri[k + j] * 2; t.P[j * 2] = pts[q] * scale; t.P[j * 2 + 1] = -pts[q + 1] * scale; (t.T[j * 2], t.T[j * 2 + 1]) = reg.Map(uv[q], uv[q + 1]); } o.Add(t); }
            }
            if (clip != null && i == end) clip = null;
        }
        return o;
    }
    static bool Inside(float[] p, float x, float y) { bool r = false; for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2) if (p[i + 1] > y != p[j + 1] > y && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) r = !r; return r; }
    const int SS = 3;   // 每像素 3×3 采样
    public static void Draw(List<Tri> tris, (int W, int H, float[] Px) tex, byte[] sheet, int stride, int dx, int dy, int w, int h, int x0, int y0)
    {
        int W = w * SS, H = h * SS; var buf = new float[W * H * 4];   // 预乘
        Span<float> c = stackalloc float[4];
        foreach (var t in tris)
        {
            float ax = (t.P[0] - x0) * SS, ay = (t.P[1] - y0) * SS, bx = (t.P[2] - x0) * SS, by = (t.P[3] - y0) * SS, cx = (t.P[4] - x0) * SS, cy = (t.P[5] - y0) * SS, area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (MathF.Abs(area) < 1e-6f) continue;
            int sx = Math.Max(0, (int)MathF.Floor(Math.Min(ax, Math.Min(bx, cx)))), ex = Math.Min(W - 1, (int)MathF.Ceiling(Math.Max(ax, Math.Max(bx, cx)))), sy = Math.Max(0, (int)MathF.Floor(Math.Min(ay, Math.Min(by, cy)))), ey = Math.Min(H - 1, (int)MathF.Ceiling(Math.Max(ay, Math.Max(by, cy))));
            for (int y = sy; y <= ey; y++) for (int x = sx; x <= ex; x++)
                {
                    float px = x + .5f, py = y + .5f, e0 = Edge(bx, by, cx, cy, px, py, area), e1 = Edge(cx, cy, ax, ay, px, py, area), e2 = Edge(ax, ay, bx, by, px, py, area); if (float.IsNaN(e0) || float.IsNaN(e1) || float.IsNaN(e2)) continue;
                    if (t.Clip != null && !Inside(t.Clip, px / SS + x0, py / SS + y0)) continue;
                    float u = e0 * t.T[0] + e1 * t.T[2] + e2 * t.T[4] - .5f, v = e0 * t.T[1] + e1 * t.T[3] + e2 * t.T[5] - .5f; int iu = (int)MathF.Floor(u), iv = (int)MathF.Floor(v); float fu = u - iu, fv = v - iv;
                    c.Clear(); for (int q = 0; q < 4; q++) { int tx = Math.Clamp(iu + (q & 1), 0, tex.W - 1), ty = Math.Clamp(iv + (q >> 1), 0, tex.H - 1); float k = ((q & 1) == 1 ? fu : 1 - fu) * (q > 1 ? fv : 1 - fv); int o = (ty * tex.W + tx) * 4; for (int j = 0; j < 4; j++) c[j] += tex.Px[o + j] * k; }
                    float al = c[3] * t.C[3]; if (al <= 0) continue; int d = (y * W + x) * 4; for (int j = 0; j < 3; j++) buf[d + j] = c[j] * t.C[j] * t.C[3] + buf[d + j] * (1 - (t.Blend == 1 ? 0 : al)); buf[d + 3] = al + buf[d + 3] * (1 - al);
                }
        }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float r = 0, g = 0, b = 0, a = 0; for (int j = 0; j < SS; j++) for (int i = 0; i < SS; i++) { int q = ((y * SS + j) * W + x * SS + i) * 4; r += buf[q]; g += buf[q + 1]; b += buf[q + 2]; a += buf[q + 3]; }
                if (a <= 0) continue; int o = ((dy + y) * stride + dx + x) * 4; sheet[o] = B(r / a); sheet[o + 1] = B(g / a); sheet[o + 2] = B(b / a); sheet[o + 3] = B(a / (SS * SS));
            }
    }
    static byte B(float v) => (byte)Math.Clamp(MathF.Round(v * 255), 0, 255);
    // 重心坐标；恰好落在边上的点只归一侧，半透明处才不会画两遍
    static float Edge(float ax, float ay, float bx, float by, float px, float py, float area) { float e = (bx - ax) * (py - ay) - (by - ay) * (px - ax); if (area < 0) { e = -e; area = -area; (ax, bx, ay, by) = (bx, ax, by, ay); } if (e < 0 || e == 0 && !(by < ay || by == ay && bx > ax)) return float.NaN; return e / area; }
}
static class Png
{
    public static (int W, int H, float[] Px) Read(string f)
    {
        var d = File.ReadAllBytes(f); int p = 8, w = 0, h = 0; var z = new MemoryStream();
        while (p < d.Length) { int n = BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(p)); var t = System.Text.Encoding.ASCII.GetString(d, p + 4, 4); if (t == "IHDR") { w = BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(p + 8)); h = BinaryPrimitives.ReadInt32BigEndian(d.AsSpan(p + 12)); if (d[p + 16] != 8 || d[p + 17] != 6 || d[p + 20] != 0) throw new Exception("只支持 8 位 RGBA 非隔行 PNG"); } if (t == "IDAT") z.Write(d, p + 8, n); p += n + 12; }
        z.Position = 0; var o = new MemoryStream(); new ZLibStream(z, CompressionMode.Decompress).CopyTo(o); var r = o.ToArray(); int st = w * 4; var px = new byte[st * h];
        for (int y = 0; y < h; y++) { int ft = r[y * (st + 1)]; for (int x = 0; x < st; x++) { int a = x >= 4 ? px[y * st + x - 4] : 0, b = y > 0 ? px[(y - 1) * st + x] : 0, c = x >= 4 && y > 0 ? px[(y - 1) * st + x - 4] : 0, q = a + b - c, pa = Math.Abs(q - a), pb = Math.Abs(q - b), pc = Math.Abs(q - c); px[y * st + x] = (byte)(r[y * (st + 1) + 1 + x] + (ft switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) / 2, _ => pa <= pb && pa <= pc ? a : pb <= pc ? b : c })); } }
        var v = new float[px.Length]; for (int i = 0; i < px.Length; i += 4) { float a = px[i + 3] / 255f; v[i] = px[i] / 255f * a; v[i + 1] = px[i + 1] / 255f * a; v[i + 2] = px[i + 2] / 255f * a; v[i + 3] = a; }   // 图集是直通透明度，这里转预乘
        return (w, h, v);
    }
    static readonly uint[] Crc = Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ c >> 1 : c >> 1; return c; }).ToArray();
    public static void Write(string f, int w, int h, byte[] px)
    {
        using var o = File.Create(f); o.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        void Chunk(string t, byte[] d) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(b, d.Length); o.Write(b); byte[] all = [.. System.Text.Encoding.ASCII.GetBytes(t), .. d]; o.Write(all); uint c = 0xffffffff; foreach (var x in all) c = Crc[(c ^ x) & 255] ^ c >> 8; BinaryPrimitives.WriteUInt32BigEndian(b, c ^ 0xffffffff); o.Write(b); }
        var hd = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(hd, w); BinaryPrimitives.WriteInt32BigEndian(hd.AsSpan(4), h); hd[8] = 8; hd[9] = 6; Chunk("IHDR", hd);
        var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { z.WriteByte(1); for (int x = 0; x < w * 4; x++) z.WriteByte((byte)(px[y * w * 4 + x] - (x >= 4 ? px[y * w * 4 + x - 4] : 0))); }
        Chunk("IDAT", m.ToArray()); Chunk("IEND", []);
    }
}

/// <summary>离线看 Q 版小人的动作：spinebake chibi <parts 目录> <输出.png> <倍率> <每行几格> 动作[:起-止:张数] ...   一格一个时刻，灰底。</summary>
static class Sheet
{
    public static void Make(string[] args)
    {
        var tex = Png.Read(args[1] + "/parts.png"); var rig = new Entelechia.Character.Chibi(File.ReadAllText(args[1] + "/parts.txt")); var scale = float.Parse(args[3]); var cols = int.Parse(args[4]);
        var shots = new List<(string, float)>();
        foreach (var a in args[5..]) { var q = a.Split(':'); var r = q[1].Split('-').Select(float.Parse).ToArray(); var n = int.Parse(q[2]); for (var i = 0; i < n; i++) shots.Add((q[0], n == 1 ? r[0] : r[0] + (r[1] - r[0]) * i / (n - 1))); }
        int w = (int)(560 * scale), h = (int)(400 * scale), W = w * Math.Min(cols, shots.Count), H = h * ((shots.Count + cols - 1) / cols); var sheet = new byte[W * H * 4];
        var all = shots.Select(s => { var m = rig.Draw(s.Item1, s.Item2, s.Item2); var o = new List<Tri>(); for (var i = 0; i < m.Indices.Count; i += 3) { var t = new Tri { C = [1, 1, 1, m.Alpha[m.Indices[i]]] }; for (var j = 0; j < 3; j++) { var k = m.Indices[i + j]; (t.P[j * 2], t.P[j * 2 + 1], t.T[j * 2], t.T[j * 2 + 1]) = (m.Points[k].X * scale, m.Points[k].Y * scale, m.Uvs[k].X, m.Uvs[k].Y); } o.Add(t); } return o; }).ToList();
        Parallel.For(0, all.Count, i => Render.Draw(all[i], tex, sheet, W, i % cols * w, i / cols * h, w, h, -(int)(250 * scale), -(int)(375 * scale)));
        for (var i = 0; i < sheet.Length; i += 4) { var a = sheet[i + 3] / 255f; var line = i / 4 % W % w == 0 || i / 4 / W % h == 0; for (var j = 0; j < 3; j++) sheet[i + j] = (byte)(sheet[i + j] * a + (line ? 90 : 112 + j * 8) * (1 - a)); sheet[i + 3] = 255; }
        Png.Write(args[2], W, H, sheet); Console.WriteLine($"{shots.Count} 格 {W}x{H}");
    }
}
