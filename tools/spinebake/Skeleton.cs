// 读取 Spine 3.8 二进制骨骼并求某一时刻的姿势。只实现明日方舟小人用得到的部分，遇到没实现的会直接报错。
#nullable disable
using System.Text;

namespace Spine38;

class Bone
{
    public string Name; public Bone Parent; public List<Bone> Children = []; public int Mode; public bool Sorted;
    public float R0, X0, Y0, SX0, SY0, HX0, HY0, Length;                 // 初始
    public float R, X, Y, SX, SY, HX, HY;                                // 本地
    public float AR, AX, AY, ASX, ASY, AHX, AHY; public bool Valid;      // 约束后的本地值
    public float A, B, C, D, WX, WY;
    public void Setup() { R = R0; X = X0; Y = Y0; SX = SX0; SY = SY0; HX = HX0; HY = HY0; }
    const float Deg = MathF.PI / 180;
    static float Cos(float d) => MathF.Cos(d * Deg); static float Sin(float d) => MathF.Sin(d * Deg);
    public void Update() => World(X, Y, R, SX, SY, HX, HY);
    public void World(float x, float y, float r, float sx, float sy, float hx, float hy)
    {
        AX = x; AY = y; AR = r; ASX = sx; ASY = sy; AHX = hx; AHY = hy; Valid = true;
        if (Parent == null) { float ry = r + 90 + hy; A = Cos(r + hx) * sx; B = Cos(ry) * sy; C = Sin(r + hx) * sx; D = Sin(ry) * sy; WX = x; WY = y; return; }
        float pa = Parent.A, pb = Parent.B, pc = Parent.C, pd = Parent.D;
        WX = pa * x + pb * y + Parent.WX; WY = pc * x + pd * y + Parent.WY;
        switch (Mode)
        {
            case 0:
                { float ry = r + 90 + hy, la = Cos(r + hx) * sx, lb = Cos(ry) * sy, lc = Sin(r + hx) * sx, ld = Sin(ry) * sy; A = pa * la + pb * lc; B = pa * lb + pb * ld; C = pc * la + pd * lc; D = pc * lb + pd * ld; return; }
            case 1:
                { float ry = r + 90 + hy; A = Cos(r + hx) * sx; B = Cos(ry) * sy; C = Sin(r + hx) * sx; D = Sin(ry) * sy; return; }
            case 2:
                {
                    float s = pa * pa + pc * pc, prx;
                    if (s > .0001f) { s = MathF.Abs(pa * pd - pb * pc) / s; pb = pc * s; pd = pa * s; prx = MathF.Atan2(pc, pa) / Deg; } else { pa = 0; pc = 0; prx = 90 - MathF.Atan2(pd, pb) / Deg; }
                    float rx = r + hx - prx, ry = r + hy - prx + 90, la = Cos(rx) * sx, lb = Cos(ry) * sy, lc = Sin(rx) * sx, ld = Sin(ry) * sy;
                    A = pa * la - pb * lc; B = pa * lb - pb * ld; C = pc * la + pd * lc; D = pc * lb + pd * ld; return;
                }
            default:
                {
                    float cos = Cos(r), sin = Sin(r), za = pa * cos + pb * sin, zc = pc * cos + pd * sin, s = MathF.Sqrt(za * za + zc * zc);
                    if (s > .00001f) s = 1 / s; za *= s; zc *= s; s = MathF.Sqrt(za * za + zc * zc);
                    if (Mode == 3 && pa * pd - pb * pc < 0) s = -s;
                    float q = MathF.PI / 2 + MathF.Atan2(zc, za), zb = MathF.Cos(q) * s, zd = MathF.Sin(q) * s, la = Cos(hx) * sx, lb = Cos(90 + hy) * sy, lc = Sin(hx) * sx, ld = Sin(90 + hy) * sy;
                    A = za * la + zb * lc; B = za * lb + zb * ld; C = zc * la + zd * lc; D = zc * lb + zd * ld; return;
                }
        }
    }
    public void Applied()
    {
        Valid = true;
        if (Parent == null) { AX = WX; AY = WY; AR = MathF.Atan2(C, A) / Deg; ASX = MathF.Sqrt(A * A + C * C); ASY = MathF.Sqrt(B * B + D * D); AHX = 0; AHY = MathF.Atan2(A * B + C * D, A * D - B * C) / Deg; return; }
        float pa = Parent.A, pb = Parent.B, pc = Parent.C, pd = Parent.D, pid = 1 / (pa * pd - pb * pc), dx = WX - Parent.WX, dy = WY - Parent.WY;
        AX = dx * pd * pid - dy * pb * pid; AY = dy * pa * pid - dx * pc * pid;
        float ia = pid * pd, id = pid * pa, ib = pid * pb, ic = pid * pc, ra = ia * A - ib * C, rb = ia * B - ib * D, rc = id * C - ic * A, rd = id * D - ic * B;
        AHX = 0; ASX = MathF.Sqrt(ra * ra + rc * rc);
        if (ASX > .0001f) { float det = ra * rd - rb * rc; ASY = det / ASX; AHY = MathF.Atan2(ra * rb + rc * rd, det) / Deg; AR = MathF.Atan2(rc, ra) / Deg; }
        else { ASX = 0; ASY = MathF.Sqrt(rb * rb + rd * rd); AHY = 0; AR = 90 - MathF.Atan2(rd, rb) / Deg; }
    }
}
class Slot { public string Name; public Bone Bone; public uint Color; public string Att0; public int Blend; public string Att; public float[] Rgba; public float[] Deform; }
class Att { public string Name, Path; public int Type, Count, End; public uint Color = 0xffffffff; public float R, X, Y, SX, SY, W, H; public float[] Uv, V; public int[] Tri, Bones; public string ParentSkin, ParentName; public bool Inherit; }
class Ik { public string Name; public int Order; public Bone[] Bones; public Bone Target; public float Mix0, Soft0, Mix, Soft; public int Bend0, Bend; public bool Comp0, Str0, Comp, Str, Uniform; }
class Tc { public string Name; public int Order; public Bone[] Bones; public Bone Target; public bool Local, Relative; public float OR, OX, OY, OSX, OSY, OHY; public float[] Mix0, Mix; }
class Timeline { public string Kind; public int Index; public string Att, Skin; public float[] T; public float[][] V; public string[] S; public float[][] Curve; public int[][] Order; }
class Anim { public string Name; public float Duration; public List<Timeline> Lines = []; }

class Skeleton
{
    public List<Bone> Bones = []; public List<Slot> Slots = []; public List<Ik> Iks = []; public List<Tc> Tcs = []; public List<Anim> Anims = []; public List<string> SkinNames = [];
    public Dictionary<(string, int, string), Att> Atts = []; public List<(string, float)> Events = [];
    public string Version; public int PathCount; List<object> cache = []; public int[] DrawOrder;
    byte[] d; int p; string[] str;
    byte By() => d[p++]; bool Bo() => d[p++] != 0; int Raw() { var v = d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]; p += 4; return v; }
    float F() => BitConverter.Int32BitsToSingle(Raw());
    int I(bool pos = true) { int r = 0, s = 0; byte b; do { b = By(); r |= (b & 127) << s; s += 7; } while ((b & 128) != 0 && s < 35); return pos ? r : (int)((uint)r >> 1) ^ -(r & 1); }
    string S() { int n = I(); if (n == 0) return null; if (n == 1) return ""; var s = Encoding.UTF8.GetString(d, p, n - 1); p += n - 1; return s; }
    string Ref() { int i = I(); return i == 0 ? null : str[i - 1]; }
    float[] Fs(int n) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = F(); return a; }
    Bone[] Bs() { var a = new Bone[I()]; for (int i = 0; i < a.Length; i++) a[i] = Bones[I()]; return a; }
    float[] Curve() { switch (By()) { case 0: return null; case 1: return []; case 2: return Fs(4); default: throw new Exception("curve @" + p); } }

    public Skeleton(byte[] data)
    {
        d = data; S(); Version = S(); if (!Version.StartsWith("3.8")) throw new Exception("需要 3.8，实际 " + Version);
        Fs(4); if (Bo()) throw new Exception("nonessential 数据未实现");
        str = new string[I()]; for (int i = 0; i < str.Length; i++) str[i] = S();
        for (int i = 0, n = I(); i < n; i++)
        {
            var b = new Bone { Name = S(), Parent = i == 0 ? null : Bones[I()], R0 = F(), X0 = F(), Y0 = F(), SX0 = F(), SY0 = F(), HX0 = F(), HY0 = F(), Length = F(), Mode = I() }; Bo(); b.Parent?.Children.Add(b); Bones.Add(b);
        }
        for (int i = 0, n = I(); i < n; i++) { var s = new Slot { Name = S(), Bone = Bones[I()], Color = (uint)Raw() }; Raw(); s.Att0 = Ref(); s.Blend = I(); Slots.Add(s); }
        for (int i = 0, n = I(); i < n; i++) { var k = new Ik { Name = S(), Order = I() }; Bo(); k.Bones = Bs(); k.Target = Bones[I()]; k.Mix0 = F(); k.Soft0 = F(); k.Bend0 = (sbyte)By(); k.Comp0 = Bo(); k.Str0 = Bo(); k.Uniform = Bo(); Iks.Add(k); }
        for (int i = 0, n = I(); i < n; i++) { var t = new Tc { Name = S(), Order = I() }; Bo(); t.Bones = Bs(); t.Target = Bones[I()]; t.Local = Bo(); t.Relative = Bo(); t.OR = F(); t.OX = F(); t.OY = F(); t.OSX = F(); t.OSY = F(); t.OHY = F(); t.Mix0 = Fs(4); Tcs.Add(t); }
        if ((PathCount = I()) > 0) throw new Exception("路径约束未实现");
        Skin(true); for (int i = 0, n = I(); i < n; i++) Skin(false);
        foreach (var a in Atts.Values.Where(a => a.Type == 3).ToList())
        {
            var k = Atts.First(x => x.Value == a).Key; var src = Atts[(a.ParentSkin ?? "default", k.Item2, a.ParentName)]; a.Uv = src.Uv; a.V = src.V; a.Tri = src.Tri; a.Bones = src.Bones; a.Count = src.Count; a.Type = 2;
        }
        var audio = new bool[I()]; for (int i = 0; i < audio.Length; i++) { Ref(); I(false); F(); S(); audio[i] = S() != null; if (audio[i]) Fs(2); }
        for (int i = 0, n = I(); i < n; i++) Anims.Add(Animation(S(), audio));
        if (p != d.Length) throw new Exception($"没有读完：{p}/{d.Length}");
        Sort();
    }
    void Skin(bool def)
    {
        string name = "default"; int slots;
        if (def) { slots = I(); if (slots == 0) return; }
        else { name = Ref(); for (int g = 0; g < 4; g++) for (int i = I(); i > 0; i--) I(); slots = I(); }
        SkinNames.Add(name);
        for (; slots > 0; slots--) { int slot = I(); for (int n = I(); n > 0; n--) { var key = Ref(); Atts[(name, slot, key)] = Attachment(key); } }
    }
    void Verts(Att a) { if (!Bo()) { a.V = Fs(a.Count * 2); return; } List<int> b = []; List<float> v = []; for (int i = 0; i < a.Count; i++) { int n = I(); b.Add(n); for (; n > 0; n--) { b.Add(I()); v.AddRange(Fs(3)); } } a.Bones = [.. b]; a.V = [.. v]; }
    Att Attachment(string key)
    {
        var a = new Att { Name = Ref() ?? key, Type = By() };
        switch (a.Type)
        {
            case 0: a.Path = Ref() ?? a.Name; a.R = F(); a.X = F(); a.Y = F(); a.SX = F(); a.SY = F(); a.W = F(); a.H = F(); a.Color = (uint)Raw(); break;
            case 1: a.Count = I(); Verts(a); break;
            case 2: a.Path = Ref() ?? a.Name; a.Color = (uint)Raw(); a.Count = I(); a.Uv = Fs(a.Count * 2); a.Tri = new int[I()]; for (int i = 0; i < a.Tri.Length; i++) a.Tri[i] = By() << 8 | By(); Verts(a); I(); break;
            case 3: a.Path = Ref() ?? a.Name; a.Color = (uint)Raw(); a.ParentSkin = Ref(); a.ParentName = Ref(); a.Inherit = Bo(); break;
            case 4: Bo(); Bo(); a.Count = I(); Verts(a); Fs(a.Count / 3); break;
            case 5: Fs(3); break;
            case 6: a.End = I(); a.Count = I(); Verts(a); break;
            default: throw new Exception("attachment type " + a.Type);
        }
        return a;
    }
    Timeline Keys(string kind, int index, Func<float[]> read, bool curve = true)
    {
        var t = new Timeline { Kind = kind, Index = index }; int n = I(); t.T = new float[n]; t.V = new float[n][]; t.Curve = new float[n][];
        for (int i = 0; i < n; i++) { t.T[i] = F(); t.V[i] = read(); if (curve && i < n - 1) t.Curve[i] = Curve(); }
        return t;
    }
    Anim Animation(string name, bool[] audio)
    {
        var a = new Anim { Name = name }; var L = a.Lines;
        for (int n = I(); n > 0; n--) { int s = I(); for (int m = I(); m > 0; m--) switch (By())
                {
                    case 0: { int c = I(); var t = new Timeline { Kind = "att", Index = s, T = new float[c], S = new string[c] }; for (int i = 0; i < c; i++) { t.T[i] = F(); t.S[i] = Ref(); } L.Add(t); break; }
                    case 1: L.Add(Keys("color", s, () => Rgba((uint)Raw()))); break;
                    case 2: L.Add(Keys("color", s, () => { var c = Rgba((uint)Raw()); Raw(); return c; })); break;
                    default: throw new Exception("slot timeline");
                } }
        for (int n = I(); n > 0; n--) { int b = I(); for (int m = I(); m > 0; m--) { int t = By(); L.Add(Keys(t switch { 0 => "rot", 1 => "pos", 2 => "scale", 3 => "shear", _ => throw new Exception("bone timeline") }, b, () => Fs(t == 0 ? 1 : 2))); } }
        for (int n = I(); n > 0; n--) { int k = I(); L.Add(Keys("ik", k, () => [F(), F(), (sbyte)By(), Bo() ? 1 : 0, Bo() ? 1 : 0])); }
        for (int n = I(); n > 0; n--) { int k = I(); L.Add(Keys("tc", k, () => Fs(4))); }
        if (I() > 0) throw new Exception("路径动画未实现");
        for (int n = I(); n > 0; n--) { var skin = SkinNames[I()]; for (int m = I(); m > 0; m--) { int s = I(); for (int q = I(); q > 0; q--) { var att = Ref(); var t = Keys("deform", s, () => { int e = I(); if (e == 0) return []; int st = I(); return [st, .. Fs(e)]; }); t.Att = att; t.Skin = skin; L.Add(t); } } }
        int o = I(); if (o > 0) { var t = new Timeline { Kind = "order", T = new float[o], Order = new int[o][] }; for (int i = 0; i < o; i++) { t.T[i] = F(); t.Order[i] = Offsets(); } L.Add(t); }
        for (int e = I(); e > 0; e--) { float time = F(); int id = I(); I(false); F(); if (Bo()) S(); if (audio[id]) Fs(2); a.Duration = Math.Max(a.Duration, time); Events.Add((name, time)); }
        foreach (var t in L) a.Duration = Math.Max(a.Duration, t.T[^1]);
        return a;
    }
    int[] Offsets()
    {
        int n = I(), c = Slots.Count; if (n == 0) return null; var o = new int[c]; Array.Fill(o, -1); var un = new List<int>(); int k = 0;
        for (; n > 0; n--) { int s = I(); while (k != s) un.Add(k++); o[k + I()] = k; k++; }
        while (k < c) un.Add(k++); int u = un.Count; for (int i = c - 1; i >= 0; i--) if (o[i] == -1) o[i] = un[--u]; return o;
    }
    public static float[] Rgba(uint c) => [(c >> 24) / 255f, (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f];

    // ── 更新顺序 ──
    void SortB(Bone b) { if (b.Sorted) return; if (b.Parent != null) SortB(b.Parent); b.Sorted = true; cache.Add(b); }
    static void ResetB(List<Bone> l) { foreach (var b in l) { if (b.Sorted) ResetB(b.Children); b.Sorted = false; } }
    void Sort()
    {
        for (int i = 0; i < Iks.Count + Tcs.Count; i++)
        {
            if (Iks.FirstOrDefault(k => k.Order == i) is { } k) { SortB(k.Target); SortB(k.Bones[0]); cache.Add(k); ResetB(k.Bones[0].Children); k.Bones[^1].Sorted = true; }
            if (Tcs.FirstOrDefault(t => t.Order == i) is { } t) { SortB(t.Target); foreach (var b in t.Bones) SortB(t.Local ? b.Parent : b); cache.Add(t); foreach (var b in t.Bones) ResetB(b.Children); foreach (var b in t.Bones) b.Sorted = true; }
        }
        foreach (var b in Bones) SortB(b);
    }

    // ── 求姿势 ──
    static float Ease(float[] c, float x)
    {
        if (c == null) return x; if (c.Length == 0) return 0; float lo = 0, hi = 1, t = x;
        for (int i = 0; i < 24; i++) { t = (lo + hi) / 2; float u = 1 - t, bx = 3 * u * u * t * c[0] + 3 * u * t * t * c[2] + t * t * t; if (bx < x) lo = t; else hi = t; }
        float w = 1 - t; return 3 * w * w * t * c[1] + 3 * w * t * t * c[3] + t * t * t;
    }
    static float Wrap(float r) => r - MathF.Round(r / 360) * 360;
    readonly Dictionary<(int, string), Att> found = [];
    public Att Find(Slot s, int i)
    {
        if (s.Att == null) return null;
        if (!found.TryGetValue((i, s.Att), out var a)) found[(i, s.Att)] = a = SkinNames.Select(n => Atts.GetValueOrDefault((n, i, s.Att))).FirstOrDefault(x => x != null);
        return a;
    }
    public void Pose(Anim a, float time)
    {
        foreach (var b in Bones) b.Setup();
        foreach (var s in Slots) { s.Att = s.Att0; s.Rgba = Rgba(s.Color); s.Deform = null; }
        foreach (var k in Iks) { k.Mix = k.Mix0; k.Soft = k.Soft0; k.Bend = k.Bend0; k.Comp = k.Comp0; k.Str = k.Str0; }
        foreach (var t in Tcs) t.Mix = (float[])t.Mix0.Clone();
        DrawOrder = Enumerable.Range(0, Slots.Count).ToArray();
        var deforms = new List<(Timeline, float[])>();
        foreach (var t in a.Lines)
        {
            if (time < t.T[0]) continue; int i = 0; while (i + 1 < t.T.Length && time >= t.T[i + 1]) i++;
            if (t.Kind == "att") { Slots[t.Index].Att = t.S[i]; continue; }
            if (t.Kind == "order") { DrawOrder = t.Order[i] ?? DrawOrder; continue; }
            bool last = i == t.T.Length - 1; float f = last ? 0 : Ease(t.Curve[i], (time - t.T[i]) / (t.T[i + 1] - t.T[i])); var v0 = t.V[i]; var v1 = last ? v0 : t.V[i + 1];
            float M(int j) => v0[j] + (v1[j] - v0[j]) * f;
            switch (t.Kind)
            {
                case "color": Slots[t.Index].Rgba = [M(0), M(1), M(2), M(3)]; break;
                case "rot": { var b = Bones[t.Index]; b.R = b.R0 + Wrap(v0[0] + Wrap(v1[0] - v0[0]) * f); break; }
                case "pos": { var b = Bones[t.Index]; b.X = b.X0 + M(0); b.Y = b.Y0 + M(1); break; }
                case "scale": { var b = Bones[t.Index]; b.SX = b.SX0 * M(0); b.SY = b.SY0 * M(1); break; }
                case "shear": { var b = Bones[t.Index]; b.HX = b.HX0 + M(0); b.HY = b.HY0 + M(1); break; }
                case "ik": { var k = Iks[t.Index]; k.Mix = M(0); k.Soft = M(1); k.Bend = (int)v0[2]; k.Comp = v0[3] > 0; k.Str = v0[4] > 0; break; }
                case "tc": Tcs[t.Index].Mix = [M(0), M(1), M(2), M(3)]; break;
                case "deform":
                    {
                        var at = Atts[(t.Skin, t.Index, t.Att)]; int len = at.Bones == null ? at.V.Length : at.V.Length / 3 * 2; var q = new float[len];
                        for (int j = 1; j < v0.Length; j++) q[(int)v0[0] + j - 1] += v0[j] * (1 - f); for (int j = 1; j < v1.Length; j++) q[(int)v1[0] + j - 1] += v1[j] * f; deforms.Add((t, q)); break;
                    }
            }
        }
        foreach (var (t, q) in deforms) if (Slots[t.Index].Att == t.Att) Slots[t.Index].Deform = q;
        // IK 的子骨头不在更新表里，求解前先用本地值初始化
        foreach (var b in Bones) { b.AR = b.R; b.AX = b.X; b.AY = b.Y; b.ASX = b.SX; b.ASY = b.SY; b.AHX = b.HX; b.AHY = b.HY; b.Valid = true; }
        foreach (var o in cache) switch (o) { case Bone b: b.Update(); break; case Ik k: Solve(k); break; case Tc c: Solve(c); break; }
    }
    const float Deg = MathF.PI / 180;
    static void Solve(Ik k)
    {
        // 约束关掉时，第二根骨头不在更新表里，要在这里补算，否则会缩到原点（坐姿的小腿）
        if (k.Mix == 0) { if (k.Bones.Length > 1) k.Bones[1].Update(); return; } float tx = k.Target.WX, ty = k.Target.WY;
        if (k.Bones.Length == 1) One(k.Bones[0], tx, ty, k.Comp, k.Str, k.Uniform, k.Mix); else Two(k.Bones[0], k.Bones[1], tx, ty, k.Bend, k.Str, k.Soft, k.Mix);
    }
    static void One(Bone b, float tx, float ty, bool comp, bool str, bool uni, float alpha)
    {
        if (!b.Valid) b.Applied(); var p = b.Parent; float pa = p.A, pb = p.B, pc = p.C, pd = p.D, rot = -b.AHX - b.AR; 
        if (b.Mode is 1) { tx -= b.WX; ty -= b.WY; }
        else
        {
            if (b.Mode == 2) { rot += MathF.Atan2(pc, pa) / Deg; float s = MathF.Abs(pa * pd - pb * pc) / (pa * pa + pc * pc); pb = -pc * s; pd = pa * s; }
            float x = tx - p.WX, y = ty - p.WY, det = pa * pd - pb * pc; tx = (x * pd - y * pb) / det - b.AX; ty = (y * pa - x * pc) / det - b.AY;
        }
        rot += MathF.Atan2(ty, tx) / Deg; if (b.ASX < 0) rot += 180; rot = Wrap(rot); float sx = b.ASX, sy = b.ASY;
        if (comp || str) { if (b.Mode is 3 or 4) { tx = 0; ty = 0; } float len = b.Length * sx, dd = MathF.Sqrt(tx * tx + ty * ty); if ((comp && dd < len || str && dd > len) && len > .0001f) { float s = (dd / len - 1) * alpha + 1; sx *= s; if (uni) sy *= s; } }
        b.World(b.AX, b.AY, b.AR + rot * alpha, sx, sy, b.AHX, b.AHY);
    }
    static void Two(Bone parent, Bone child, float tx, float ty, int bend, bool stretch, float soft, float alpha)
    {
        if (!parent.Valid) parent.Applied(); if (!child.Valid) child.Applied();
        float px = parent.AX, py = parent.AY, psx = parent.ASX, sx = psx, psy = parent.ASY, csx = child.ASX; int os1, os2, s2;
        if (psx < 0) { psx = -psx; os1 = 180; s2 = -1; } else { os1 = 0; s2 = 1; } if (psy < 0) { psy = -psy; s2 = -s2; } if (csx < 0) { csx = -csx; os2 = 180; } else os2 = 0;
        float cx = child.AX, cy, cwx, cwy, a = parent.A, b = parent.B, c = parent.C, d = parent.D; bool u = MathF.Abs(psx - psy) <= .0001f;
        if (!u) { cy = 0; cwx = a * cx + parent.WX; cwy = c * cx + parent.WY; } else { cy = child.AY; cwx = a * cx + b * cy + parent.WX; cwy = c * cx + d * cy + parent.WY; }
        var pp = parent.Parent; a = pp.A; b = pp.B; c = pp.C; d = pp.D; float id = 1 / (a * d - b * c), x = cwx - pp.WX, y = cwy - pp.WY, dx = (x * d - y * b) * id - px, dy = (y * a - x * c) * id - py, l1 = MathF.Sqrt(dx * dx + dy * dy), l2 = child.Length * csx, a1, a2;
        if (l1 < .0001f) { One(parent, tx, ty, false, stretch, false, alpha); child.World(cx, cy, 0, child.ASX, child.ASY, child.AHX, child.AHY); return; }
        x = tx - pp.WX; y = ty - pp.WY; tx = (x * d - y * b) * id - px; ty = (y * a - x * c) * id - py; float dd = tx * tx + ty * ty;
        if (soft != 0) { soft *= psx * (csx + 1) / 2; float td = MathF.Sqrt(dd), sd = td - l1 - l2 * psx + soft; if (sd > 0) { float q = Math.Min(1, sd / (soft * 2)) - 1; q = (sd - soft * (1 - q * q)) / td; tx -= q * tx; ty -= q * ty; dd = tx * tx + ty * ty; } }
        if (u)
        {
            l2 *= psx; float cos = (dd - l1 * l1 - l2 * l2) / (2 * l1 * l2); if (cos < -1) cos = -1; else if (cos > 1) { cos = 1; if (stretch) sx *= (MathF.Sqrt(dd) / (l1 + l2) - 1) * alpha + 1; }
            a2 = MathF.Acos(cos) * bend; a = l1 + l2 * cos; b = l2 * MathF.Sin(a2); a1 = MathF.Atan2(ty * a - tx * b, tx * a + ty * b);
        }
        else
        {
            a = psx * l2; b = psy * l2; float aa = a * a, bb = b * b, ta = MathF.Atan2(ty, tx); c = bb * l1 * l1 + aa * dd - aa * bb; float c1 = -2 * bb * l1, c2 = bb - aa; d = c1 * c1 - 4 * c2 * c; bool done = false; a1 = a2 = 0;
            if (d >= 0) { float q = MathF.Sqrt(d); if (c1 < 0) q = -q; q = -(c1 + q) / 2; float r0 = q / c2, r1 = c / q, r = MathF.Abs(r0) < MathF.Abs(r1) ? r0 : r1; if (r * r <= dd) { y = MathF.Sqrt(dd - r * r) * bend; a1 = ta - MathF.Atan2(y, r); a2 = MathF.Atan2(y / psy, (r - l1) / psx); done = true; } }
            if (!done)
            {
                float minA = MathF.PI, minX = l1 - a, minD = minX * minX, minY = 0, maxA = 0, maxX = l1 + a, maxD = maxX * maxX, maxY = 0; c = -a * l1 / (aa - bb);
                if (c >= -1 && c <= 1) { c = MathF.Acos(c); x = a * MathF.Cos(c) + l1; y = b * MathF.Sin(c); d = x * x + y * y; if (d < minD) { minA = c; minD = d; minX = x; minY = y; } if (d > maxD) { maxA = c; maxD = d; maxX = x; maxY = y; } }
                if (dd <= (minD + maxD) / 2) { a1 = ta - MathF.Atan2(minY * bend, minX); a2 = minA * bend; } else { a1 = ta - MathF.Atan2(maxY * bend, maxX); a2 = maxA * bend; }
            }
        }
        float os = MathF.Atan2(cy, cx) * s2; a1 = Wrap((a1 - os) / Deg + os1 - parent.AR); parent.World(px, py, parent.AR + a1 * alpha, sx, parent.ASY, 0, 0);
        a2 = Wrap(((a2 + os) / Deg - child.AHX) * s2 + os2 - child.AR); child.World(cx, cy, child.AR + a2 * alpha, child.ASX, child.ASY, child.AHX, child.AHY);
    }
    static void Solve(Tc t)
    {
        float rm = t.Mix[0], tm = t.Mix[1], sm = t.Mix[2], hm = t.Mix[3]; if (rm == 0 && tm == 0 && sm == 0 && hm == 0) return; var g = t.Target;
        if (t.Local)
        {
            if (!g.Valid) g.Applied();
            foreach (var b in t.Bones)
            {
                if (!b.Valid) b.Applied(); float r = b.AR, x = b.AX, y = b.AY, sx = b.ASX, sy = b.ASY, hy = b.AHY;
                if (t.Relative) { r += (g.AR + t.OR) * rm; x += (g.AX + t.OX) * tm; y += (g.AY + t.OY) * tm; sx *= (g.ASX - 1 + t.OSX) * sm + 1; sy *= (g.ASY - 1 + t.OSY) * sm + 1; hy += (g.AHY + t.OHY) * hm; }
                else { r += Wrap(g.AR - r + t.OR) * rm; x += (g.AX - x + t.OX) * tm; y += (g.AY - y + t.OY) * tm; if (sx > .00001f) sx = (sx + (g.ASX - sx + t.OSX) * sm) / sx; if (sy > .00001f) sy = (sy + (g.ASY - sy + t.OSY) * sm) / sy; hy += Wrap(g.AHY - hy + t.OHY) * hm; }
                b.World(x, y, r, sx, sy, b.AHX, hy);
            }
            return;
        }
        float ta = g.A, tb = g.B, tc = g.C, td = g.D, refl = ta * td - tb * tc > 0 ? Deg : -Deg, or = t.OR * refl, ohy = t.OHY * refl; float WrapR(float r) => r - MathF.Round(r / (2 * MathF.PI)) * 2 * MathF.PI;
        foreach (var bo in t.Bones)
        {
            if (rm != 0) { float r = MathF.Atan2(tc, ta) + or; if (!t.Relative) r -= MathF.Atan2(bo.C, bo.A); r = WrapR(r) * rm; float cos = MathF.Cos(r), sin = MathF.Sin(r), a = bo.A, b = bo.B, c = bo.C, d = bo.D; bo.A = cos * a - sin * c; bo.B = cos * b - sin * d; bo.C = sin * a + cos * c; bo.D = sin * b + cos * d; }
            if (tm != 0) { float x = ta * t.OX + tb * t.OY + g.WX, y = tc * t.OX + td * t.OY + g.WY; if (t.Relative) { bo.WX += (t.OX * ta + t.OY * tb + g.WX) * tm; bo.WY += y * tm; } else { bo.WX += (x - bo.WX) * tm; bo.WY += (y - bo.WY) * tm; } }
            if (sm > 0)
            {
                float ts = MathF.Sqrt(ta * ta + tc * tc), s; if (t.Relative) s = (ts - 1 + t.OSX) * sm + 1; else { s = MathF.Sqrt(bo.A * bo.A + bo.C * bo.C); if (s > .00001f) s = (s + (ts - s + t.OSX) * sm) / s; } bo.A *= s; bo.C *= s;
                ts = MathF.Sqrt(tb * tb + td * td); if (t.Relative) s = (ts - 1 + t.OSY) * sm + 1; else { s = MathF.Sqrt(bo.B * bo.B + bo.D * bo.D); if (s > .00001f) s = (s + (ts - s + t.OSY) * sm) / s; } bo.B *= s; bo.D *= s;
            }
            if (hm > 0) { float r = MathF.Atan2(td, tb) - MathF.Atan2(tc, ta), by = MathF.Atan2(bo.D, bo.B); if (t.Relative) r = by + (WrapR(r) + ohy - MathF.PI / 2) * hm; else r = by + (WrapR(r - (by - MathF.Atan2(bo.C, bo.A))) + ohy) * hm; float s = MathF.Sqrt(bo.B * bo.B + bo.D * bo.D); bo.B = MathF.Cos(r) * s; bo.D = MathF.Sin(r) * s; }
            bo.Valid = false;
        }
    }
    /// 可见附件的顶点、贴图坐标（0..1，相对原图）和三角形
    public (float[] Pts, float[] Uv, int[] Tri) Shape(Slot s, Att a, Region reg)
    {
        if (a.Type == 2) return (Points(s, a), a.Uv, a.Tri);
        float u0 = reg.OX / reg.OW, u1 = (reg.OX + reg.W) / reg.OW, v0 = (reg.OH - reg.OY - reg.H) / reg.OH, v1 = (reg.OH - reg.OY) / reg.OH, co = MathF.Cos(a.R * Deg), si = MathF.Sin(a.R * Deg);
        float[] uv = [u0, v0, u1, v0, u1, v1, u0, v1], pts = new float[8]; var b = s.Bone;
        for (int k = 0; k < 8; k += 2) { float x = (uv[k] - .5f) * a.W * a.SX, y = (.5f - uv[k + 1]) * a.H * a.SY, X = x * co - y * si + a.X, Y = x * si + y * co + a.Y; pts[k] = b.A * X + b.B * Y + b.WX; pts[k + 1] = b.C * X + b.D * Y + b.WY; }
        return (pts, uv, [0, 1, 2, 0, 2, 3]);
    }
    /// 附件的世界坐标（x,y 交替）
    public float[] Points(Slot s, Att a)
    {
        var o = new float[a.Count * 2]; var q = s.Deform;
        if (a.Bones == null) { var b = s.Bone; for (int i = 0; i < o.Length; i += 2) { float x = a.V[i] + (q?[i] ?? 0), y = a.V[i + 1] + (q?[i + 1] ?? 0); o[i] = b.A * x + b.B * y + b.WX; o[i + 1] = b.C * x + b.D * y + b.WY; } return o; }
        for (int i = 0, k = 0, v = 0, f = 0; i < a.Count; i++) for (int n = a.Bones[k++]; n > 0; n--, v += 3, f += 2) { var b = Bones[a.Bones[k++]]; float x = a.V[v] + (q?[f] ?? 0), y = a.V[v + 1] + (q?[f + 1] ?? 0), w = a.V[v + 2]; o[i * 2] += (b.A * x + b.B * y + b.WX) * w; o[i * 2 + 1] += (b.C * x + b.D * y + b.WY) * w; }
        return o;
    }
}

/// 图集里的一块
class Region
{
    public float X, Y, W, H, OX, OY, OW, OH; public bool Rot;
    public static Dictionary<string, Region> Load(IEnumerable<string> lines)
    {
        var o = new Dictionary<string, Region>(); Region r = null;
        foreach (var raw in lines)
        {
            if (raw.Trim() == "") continue; if (!raw.StartsWith(' ')) { if (!raw.Contains(':') && !raw.EndsWith(".png")) o[raw.Trim()] = r = new Region(); continue; }
            var kv = raw.Split(':'); var v = kv[1].Split(',').Select(s => s.Trim()).ToArray(); float N(int i) => float.Parse(v[i]);
            switch (kv[0].Trim()) { case "rotate": r.Rot = v[0] is "true" or "90"; break; case "xy": r.X = N(0); r.Y = N(1); break; case "size": r.W = N(0); r.H = N(1); break; case "orig": r.OW = N(0); r.OH = N(1); break; case "offset": r.OX = N(0); r.OY = N(1); break; }
        }
        return o;
    }
    // 原图 (0..1, 上为 0) → 图集像素
    public (float, float) Map(float u, float v) => Rot ? (X - (OH - OY - H) + v * OH, Y - (OW - OX - W) + (1 - u) * OW) : (X - OX + u * OW, Y - (OH - OY - H) + v * OH);
}
