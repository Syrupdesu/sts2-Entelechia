namespace EntelechiaFX;

/// <summary>配色：绯红、骨白、烛金，墨色描边。</summary>
internal static class Pal
{
    public static readonly Color Ink = new("1d0a12");
    public static readonly Color Deep = new("6b0b22");
    public static readonly Color Blood = new("b3122f");
    public static readonly Color Rose = new("e8506a");
    public static readonly Color Bone = new("fbeae4");
    public static readonly Color Flame = new("ee7a22");
    public static readonly Color Gold = new("ffc04a");
    public static readonly Color Cream = new("fff4cf");
    public static readonly Color Wax = new("f3e6d4");
    public static readonly Color WaxShade = new("cfae9c");
    public static readonly Color Pink = new("ff9db0");
    public static readonly Color Moon = new("ffe0bd");
    // 灵：褪了色的蓝
    public static readonly Color SoulDeep = new("2b357f"), Soul = new("8790e6"), SoulPale = new("d9dcff");
    // 火焰的四层：墨边、外焰、内焰、芯
    public static readonly Color[] Fire = [Deep, Flame, Gold, Cream], SoulFire = [SoulDeep, Soul, SoulPale, Colors.White], FleshFire = [Deep, Blood, Rose, Bone];
    /// <summary>玫瑰的三种颜色：花瓣、暗面。</summary>
    public static readonly (Color Face, Color Shade)[] Roses = [(new("d41f3d"), new("8f1029")), (Pink, new("e0607c")), (new("fff3f0"), new("d9c3d0"))];
}

/// <summary>赛璐璐画笔：硬边色块、墨线描边、羽化一像素抗锯齿，一次提交整批三角形。</summary>
internal sealed class Ink
{
    private readonly List<Vector2> _p = [];
    private readonly List<Color> _c = [];
    private readonly List<int> _i = [];
    private static readonly Rid None = default;

    public void Clear() { _p.Clear(); _c.Clear(); _i.Clear(); }

    public void Flush(Rid canvas)
    {
        if (_i.Count > 0) RenderingServer.CanvasItemAddTriangleArray(canvas, _i.ToArray(), _p.ToArray(), _c.ToArray(), null, null, null, None);
    }

    private int V(Vector2 p, Color c) { _p.Add(p); _c.Add(c); return _p.Count - 1; }

    private readonly List<Vector2> _n = [];

    /// <summary>填充一个（从中心看得到所有边的）形状。<paramref name="grow"/> 往外扩，用来画描边。</summary>
    public void Fill(ReadOnlySpan<Vector2> pts, Color color, float grow = 0)
    {
        if (pts.Length < 3 || color.A <= .003f) return;
        var mid = Vector2.Zero; var area = 0f;
        for (var i = 0; i < pts.Length; i++) { mid += pts[i]; area += pts[i].Cross(pts[(i + 1) % pts.Length]); }
        mid /= pts.Length;
        var side = area > 0 ? 1f : -1f;
        _n.Clear();
        for (var i = 0; i < pts.Length; i++)
        {
            var a = (pts[i] - pts[(i + pts.Length - 1) % pts.Length]).Normalized(); var b = (pts[(i + 1) % pts.Length] - pts[i]).Normalized();
            var na = new Vector2(a.Y, -a.X) * side; var nb = new Vector2(b.Y, -b.X) * side;
            var n = na + nb; var len = n.Length();
            // 尖角处限制外扩，免得描边拉出长刺
            _n.Add(len < .01f ? na : n / len * Math.Min(2 / len, 2.2f));
        }
        var clear = color with { A = 0 };
        var center = V(mid, color); var start = _p.Count;
        for (var i = 0; i < pts.Length; i++) { V(pts[i] + _n[i] * (grow - .5f), color); V(pts[i] + _n[i] * (grow + .7f), clear); }
        for (var i = 0; i < pts.Length; i++)
        {
            var a = start + i * 2; var b = start + (i + 1) % pts.Length * 2;
            _i.AddRange([center, a, b, a, a + 1, b + 1, a, b + 1, b]);
        }
    }

    /// <summary>沿折线的带子，两侧宽度可以不同（<paramref name="left"/> 是行进方向左手边）。</summary>
    public void Band(IReadOnlyList<Vector2> pts, Func<float, float> left, Func<float, float> right, Color color, float grow = 0)
    {
        var n = pts.Count;
        if (n < 2 || color.A <= .003f) return;
        var clear = color with { A = 0 }; var start = _p.Count;
        for (var i = 0; i < n; i++)
        {
            var d = (pts[Math.Min(i + 1, n - 1)] - pts[Math.Max(i - 1, 0)]).Normalized(); var side = new Vector2(d.Y, -d.X);
            var t = i / (n - 1f); var (a, b) = (left(t) + grow, right(t) + grow);
            V(pts[i] + side * (a + .7f), clear); V(pts[i] + side * (a - .5f), color);
            V(pts[i] - side * (b - .5f), color); V(pts[i] - side * (b + .7f), clear);
        }
        for (var i = 0; i < n - 1; i++)
            for (var k = 0; k < 3; k++) { var a = start + i * 4 + k; _i.AddRange([a, a + 1, a + 5, a, a + 5, a + 4]); }
    }

    public void Band(IReadOnlyList<Vector2> pts, Func<float, float> half, Color color, float grow = 0) => Band(pts, half, half, color, grow);

    // ── 形状 ──
    private readonly Vector2[] _drop = new Vector2[14], _oval = new Vector2[16], _disc = new Vector2[72], _petal = new Vector2[12], _tongue = new Vector2[28], _needle = new Vector2[4];

    /// <summary>血滴：圆头朝 <paramref name="dir"/>，<paramref name="stretch"/> 越大尾巴越长。</summary>
    public void Drop(Vector2 at, Vector2 dir, float r, float stretch, Color color, float grow = 0)
    {
        var side = new Vector2(-dir.Y, dir.X);
        for (var i = 0; i < _drop.Length; i++)
        {
            var a = MathF.Tau * i / _drop.Length; var (s, c) = MathF.SinCos(a);
            // 尾部收成尖
            var back = c < 0 ? -c : 0;
            _drop[i] = at + dir * (c * r * (c < 0 ? stretch : 1)) + side * (s * r * (1 - .55f * back * back * Math.Min(1, stretch - 1)));
        }
        Fill(_drop, color, grow);
    }

    public void Oval(Vector2 at, float rx, float ry, Color color, float grow = 0)
    {
        // 大的圆多分几段，免得看出棱角
        var pts = Math.Max(rx, ry) > 30 ? _disc : _oval;
        for (var i = 0; i < pts.Length; i++) { var (s, c) = MathF.SinCos(MathF.Tau * i / pts.Length); pts[i] = at + new Vector2(c * rx, s * ry); }
        Fill(pts, color, grow);
    }

    /// <summary>花瓣：一头尖、一头带缺口，<paramref name="turn"/> 是翻转（-1 到 1）。</summary>
    public void Petal(Vector2 at, float angle, float size, float turn, Color color, float grow = 0)
    {
        ReadOnlySpan<float> x = [-1, -.72f, -.2f, .4f, .82f, .96f, .74f, .96f, .82f, .4f, -.2f, -.72f], y = [0, .3f, .62f, .72f, .56f, .26f, 0, -.26f, -.56f, -.72f, -.62f, -.3f];
        var (s, c) = MathF.SinCos(angle); var flat = Math.Abs(turn) < .18f ? .18f : turn;
        for (var i = 0; i < _petal.Length; i++) { var (px, py) = (x[i] * size, y[i] * size * flat); _petal[i] = at + new Vector2(px * c - py * s, px * s + py * c); }
        Fill(_petal, color, grow);
    }

    /// <summary>火舌：从底部往 <paramref name="up"/> 方向长，<paramref name="sway"/> 是尖端摆动。</summary>
    public void Tongue(Vector2 foot, Vector2 up, float height, float width, float sway, Color color, float grow = 0)
    {
        var side = new Vector2(-up.Y, up.X); const int n = 14;
        for (var i = 0; i < n; i++)
        {
            var t = i / (n - 1f); var w = width * MathF.Sqrt(Math.Min(1, t * 3.4f + .04f)) * MathF.Pow(1 - t, .8f) * 1.12f;
            var mid = foot + up * (height * t) + side * (sway * t * t);
            _tongue[i] = mid + side * w; _tongue[^(i + 1)] = mid - side * w;
        }
        Fill(_tongue, color, grow);
    }

    /// <summary>三层火焰：橙、金、奶油色的芯。</summary>
    public void Flame(Vector2 foot, float height, float width, float phase, float grow = 2)
    {
        for (var layer = 0; layer < 4; layer++) Flame(foot, height, width, phase, grow, layer);
    }

    /// <summary>只画火焰的一层（0 墨边、1 橙、2 金、3 芯）。一群火苗按层画，会融成一整团火。</summary>
    public void Flame(Vector2 foot, float height, float width, float phase, float grow, int layer, Color[]? set = null)
    {
        var sway = (MathF.Sin(phase) + .5f * MathF.Sin(phase * 2.3f + 1)) * width * .42f; var h = height * (1 + .07f * MathF.Sin(phase * 1.7f));
        var up = Vector2.Up; set ??= Pal.Fire;
        switch (layer)
        {
            case 0: if (grow > 0) Tongue(foot, up, h, width, sway, set[0], grow); break;
            case 1: Tongue(foot, up, h, width, sway, set[1]); break;
            case 2: Tongue(foot + up * h * .03f, up, h * .74f, width * .7f, sway * .7f, set[2]); break;
            default: Tongue(foot + up * h * .06f, up, h * .45f, width * .4f, sway * .4f, set[3]); break;
        }
    }

    private readonly Vector2[] _star = new Vector2[8];
    /// <summary>四角星：刀光一闪。</summary>
    public void Star(Vector2 at, float r, float angle, Color color, float grow = 0)
    {
        for (var i = 0; i < 8; i++) _star[i] = at + Stage.Dir(angle + MathF.PI / 4 * i) * (i % 2 == 0 ? r : r * .27f);
        Fill(_star, color, grow);
    }

    private readonly List<Vector2> _coil = [];
    /// <summary>一朵玫瑰：一圈外瓣、一圈内瓣，花心是墨线卷出来的。</summary>
    public void Rose(Vector2 at, float r, float angle, (Color Face, Color Shade) tint, float line = 2.6f)
    {
        if (r < 1.5f) return;
        const int n = 5;
        for (var i = 0; i < n; i++) Oval(at + Stage.Dir(angle + MathF.Tau * i / n) * r * .5f, r * .54f, r * .54f, Pal.Ink, line);
        for (var i = 0; i < n; i++)
        {
            // 每一瓣压住前一瓣，瓣与瓣之间留一道墨线
            var p = at + Stage.Dir(angle + MathF.Tau * i / n) * r * .5f;
            Oval(p, r * .54f, r * .54f, Pal.Ink, line * .25f); Oval(p, r * .51f, r * .51f, tint.Shade); Oval(p - new Vector2(r, r) * .05f, r * .43f, r * .43f, tint.Face);
        }
        Oval(at, r * .5f, r * .5f, Pal.Ink, line * .4f); Oval(at, r * .5f, r * .5f, tint.Shade); Oval(at - new Vector2(r, r) * .04f, r * .43f, r * .43f, tint.Face);
        _coil.Clear();
        for (var i = 0; i <= 26; i++) { var u = i / 26f; _coil.Add(at + Stage.Dir(angle * 1.7f + u * 10.5f) * r * (.05f + .36f * u)); }
        Band(_coil, u => line * .42f * (1 - .5f * u), Pal.Ink);
    }

    /// <summary>两头尖的针，刀口用。</summary>
    public void Needle(Vector2 at, Vector2 dir, float half, float width, Color color, float grow = 0)
    {
        if (width < .7f) return; // 收到头发丝那么细时直接断开，不留一条线
        var side = new Vector2(-dir.Y, dir.X);
        (_needle[0], _needle[1], _needle[2], _needle[3]) = (at + dir * half, at + side * width, at - dir * half, at - side * width);
        Fill(_needle, color, grow);
    }
}
