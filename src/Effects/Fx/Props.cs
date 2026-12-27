namespace EntelechiaFX;

/// <summary>道具：都照卡图画，坐标原点写在各自的说明里，单位是像素。</summary>
internal static class Props
{
    private static readonly Color Steel = new("37303f"), SteelLit = new("5a5066"), Edge = new("d9d2e6"), Wood = new("8a4c2b"), WoodDark = new("5c2d1c"), WoodLit = new("b9713f");
    public static readonly Color Blue = new("2b57e0"), Night = new("241a3d"), Warm = new("ffb648"), Leaf = new("4f8a45"), LeafDark = new("2f5a33");

    /// <summary>她的镰刀。原点在刃和杆的接头，杆朝下，刃往左弯。<paramref name="blood"/> 是血沿刃口漫过多少。</summary>
    public static void Scythe(Pen p, float blood = 0, bool ghost = false)
    {
        var (dark, lit, edge, bone) = ghost ? (Pal.SoulDeep, Pal.Soul, Pal.SoulPale, Colors.White) : (Steel, SteelLit, Edge, Pal.Bone);
        p.L(dark, 6, 0, 0, 0, 340); p.M(lit, 1.6f, -2, 20, -2, 335);
        p.F(dark, -10, 40, 10, 40, 10, 76, -10, 76); p.F(dark, -9, 170, 9, 170, 9, 196, -9, 196);
        var arc = p.Bend(16, 8, -92, -118, -232, 62, 30); var k = p.K; var s = p.S; var a = p.A;
        float Up(float u) => s * 15 * MathF.Pow(1 - u, .6f); float Low(float u) => s * 34 * MathF.Pow(1 - u, .7f) * Math.Min(1, .6f + u * 3);
        // 行进方向往左，外缘在右手边
        var mirror = (arc[1] - arc[0]).Cross(p.P(0, 100) - p.P(0, 0)) > 0;
        void Band(Func<float, float> outer, Func<float, float> inner, Color c, float grow = 0) { if (mirror) k.Band(arc, outer, inner, c with { A = a }, grow); else k.Band(arc, inner, outer, c with { A = a }, grow); }
        Band(Up, Low, Pal.Ink, p.Line); Band(Up, Low, dark);
        Band(u => -Low(u) * .22f, Low, edge); Band(u => -Low(u) * .62f, Low, bone);
        if (blood > .01f) Band(u => u < blood ? -Low(u) * .3f : 0, u => u < blood ? Low(u) : 0, Pal.Blood);
        p.F(dark, -16, -14, 18, -16, 20, 22, -14, 24);
        if (!ghost) p.At(16, 30, .16f).F(Blue, 0, 0, 13, 0, 13, 26, 0, 26);
    }

    /// <summary>蜡烛，原点在底部中间，高 50。</summary>
    public static void Candle(Pen p, float time, float lit = 1, Color? wax = null)
    {
        p.F(wax ?? Pal.Wax, -10, -46, -4, -49, 5, -48, 10, -45, 10, -2, 4, 0, -5, 0, -10, -2);
        p.N(wax == null ? Pal.WaxShade : wax.Value.Darkened(.18f), 3, -46, 10, -45, 10, -2, 4, 0, 4, -20);
        p.N(Pal.Cream, -10, -46, -4, -48, -3, -30, -6, -25, -9, -29);
        p.M(Pal.Ink, 1.5f, 0, -56, 0, -47);
        if (lit > .02f) p.Flame(0, -51, 34 * lit, 10 * (.7f + .3f * lit), time);
    }

    /// <summary>小石榴（她的蝙蝠），原点在身体中心。<paramref name="flap"/> 从 -1 到 1。</summary>
    public static void Bat(Pen p, float flap, bool bite = false)
    {
        for (var i = 0; i < 2; i++)
        {
            var w = p.At(i == 0 ? 16 : -16, -4, 0, 1, i == 1);
            var up = -34 * flap;
            w.F(new Color("c99f78"), 0, -10, 40, -22 + up * .7f, 96, -26 + up, 108, 4 + up * .8f, 88, 2 + up * .5f, 74, 20 + up * .3f, 56, 10 + up * .2f, 40, 24, 22, 12, 2, 16);
            w.M(new Color("8d6444"), 1.4f, 6, 0, 44, -12 + up * .6f, 92, -18 + up * .95f); w.M(new Color("8d6444"), 1.2f, 40, -10 + up * .6f, 72, 14 + up * .3f);
        }
        p.F(Pal.Wax, -20, -14, -24, -46, -4, -24); p.F(Pal.Wax, 20, -14, 24, -46, 4, -24); p.N(Pal.Pink, -17, -20, -20, -37, -9, -24); p.N(Pal.Pink, 17, -20, 20, -37, 9, -24);
        p.O(Pal.Wax, 0, 0, 27, 24); p.N(new Color("c98d58"), -22, -10, -12, -21, 2, -22, -4, -10);
        p.Q(Pal.Ink, -9, -3, 3.4f, 4.4f); p.Q(Pal.Ink, 9, -3, 3.4f, 4.4f);
        if (bite) { p.Q(Pal.Deep, 0, 10, 9, 8); p.N(Pal.Bone, -7, 4, -2, 4, -4.5f, 12); p.N(Pal.Bone, 7, 4, 2, 4, 4.5f, 12); } else p.M(Pal.Ink, 1.2f, -5, 7, 0, 10, 5, 7);
    }

    /// <summary>她的剪影：帽子、尖耳、披肩。原点在脚底，约 330 高。</summary>
    public static void Shade(Pen p, Color c, float eyes)
    {
        p.N(c, -70, 0, -96, -60, -84, -130, -46, -176, 46, -176, 84, -130, 96, -60, 70, 0);
        p.Q(c, 0, -214, 66, 58); p.N(c, -52, -226, -132, -250, -58, -192); p.N(c, 52, -226, 132, -250, 58, -192);
        p.At(0, -252, -.06f).Q(c, 0, 0, 122, 24); p.At(0, -252, -.06f).N(c, -66, 4, -62, -56, -34, -78, 34, -78, 62, -56, 66, 4);
        if (eyes > .02f) { p.Q(new Color("ff5a2e"), -25, -212, 10, 13 * eyes); p.Q(new Color("ff5a2e"), 25, -212, 10, 13 * eyes); }
    }

    /// <summary>心：原点在中心，宽约 120。里面的血到 <paramref name="level"/>（0–1）。</summary>
    public static void Heart(Pen p, float level, float time, Color? back = null)
    {
        Span<float> xy = stackalloc float[72];
        for (var i = 0; i < 36; i++) { var t = MathF.Tau * i / 36; var s = MathF.Sin(t); xy[i * 2] = 60 * s * s * s; xy[i * 2 + 1] = -(48 * MathF.Cos(t) - 19 * MathF.Cos(2 * t) - 8 * MathF.Cos(3 * t) - 3.5f * MathF.Cos(4 * t)); }
        p.F(back ?? Pal.Bone, xy); Fluid(p, xy, 56 - 100 * level, time);
        p.M(Pal.Bone, 3.4f, p.Arc(-30, -20, 20, 22, 3.5f, 4.6f, 8));
    }

    /// <summary>把形状里 <paramref name="top"/> 以下的部分灌满血。</summary>
    private static void Fluid(Pen p, Span<float> xy, float top, float time)
    {
        var low = float.MinValue; for (var i = 1; i < xy.Length; i += 2) low = Math.Max(low, xy[i]); if (top > low - 6) return;
        Span<float> a = stackalloc float[xy.Length], b = stackalloc float[xy.Length];
        for (var i = 0; i < xy.Length; i += 2)
        {
            var wave = MathF.Sin(xy[i] * .09f + time * 7) * 3.2f; a[i] = xy[i] * .94f; a[i + 1] = Math.Max(xy[i + 1] * .95f, top + wave);
            b[i] = Math.Max(4, a[i]); b[i + 1] = a[i + 1];
        }
        p.N(Pal.Blood, a); p.N(Pal.Deep, b);
    }

    /// <summary>高脚杯，原点在杯口中间，高约 130。</summary>
    public static void Glass(Pen p, float level, float time)
    {
        p.L(Pal.Bone, 3.4f, 0, 74, 0, 122); p.O(Pal.Bone, 0, 124, 30, 5);
        Span<float> xy = stackalloc float[52]; var n = 0;
        for (var i = 0; i <= 24; i++) { var t = MathF.PI * i / 24; var c = MathF.Cos(t); xy[n++] = 46 * MathF.Sign(c) * MathF.Pow(Math.Abs(c), .7f); xy[n++] = 76 * MathF.Pow(MathF.Sin(t), .8f); }
        xy[n++] = -46; xy[n++] = -1;
        p.F(new Color("f6e9f2"), xy[..n]); Fluid(p, xy[..n], 74 - 60 * level, time); p.M(Pal.Bone, 3, p.Arc(0, 0, 34, 58, 2.7f, 2.05f, 8)); p.L(Pal.Bone, 1.5f, -46, 0, 46, 0);
    }

    /// <summary>小船，原点在船底中间，船头朝右。船尾挂一盏灯。</summary>
    public static void Boat(Pen p, float time)
    {
        p.L(WoodDark, 3, -96, -22, -100, -98); p.O(Pal.Cream, -100, -108, 15, 15); p.Q(Colors.White, -103, -111, 6, 6);
        p.F(Wood, -112, -34, -78, -20, 0, -14, 78, -24, 126, -54, 108, -14, 66, 14, 0, 22, -66, 14, -98, -6); p.N(WoodDark, -98, -8, 0, 2, 108, -16, 66, 13, 0, 20, -66, 13);
        p.M(WoodLit, 2, -92, -24, 0, -9, 90, -26);
    }

    public static void Letter(Pen p, float seal = 1) => ThrownLetter.Draw(p.K, p.P(0, 0), p.D(0).Angle(), p.S, seal);

    /// <summary>纸：原点在上沿中间，<paramref name="open"/> 是展开了多少。底边撕成锯齿。</summary>
    public static void Paper(Pen p, float open)
    {
        var h = 150 * open; if (h < 12) { p.L(Pal.Bone, 5, -50, 0, 50, 0); return; }
        p.F(Pal.Bone, -50, 0, 50, 0, 50, h, 37, h + 9, 25, h, 12, h + 9, 0, h, -12, h + 9, -25, h, -37, h + 9, -50, h);
        for (var i = 0; i < 4; i++) { var y = 22 + i * 19; if (y < h - 8) p.M(new Color("9a8f98"), 2, -36, y, i % 2 == 0 ? 18 : 6, y); if (y < h - 8 && i is 1 or 3) p.Q(Pal.Blood, 33, y, 5, 6); }
    }

    /// <summary>钟，原点在中心。</summary>
    public static void Clock(Pen p, float r, float minute, float hour)
    {
        p.O(Steel, 0, 0, r, r); p.Q(Pal.Bone, 0, 0, r * .86f, r * .86f);
        for (var i = 0; i < 12; i++) { var d = Stage.Dir(MathF.Tau * i / 12); p.M(Pal.Ink, i % 3 == 0 ? 2.6f : 1.5f, d.X * r * .66f, d.Y * r * .66f, d.X * r * .78f, d.Y * r * .78f); }
        var (h, m) = (Stage.Dir(hour), Stage.Dir(minute)); p.M(Pal.Ink, 4, 0, 0, h.X * r * .42f, h.Y * r * .42f); p.M(Pal.Blood, 2.8f, -m.X * r * .12f, -m.Y * r * .12f, m.X * r * .66f, m.Y * r * .66f); p.Q(Pal.Ink, 0, 0, 5, 5);
    }

    /// <summary>拍立得，原点在中心，宽 84。</summary>
    public static void Photo(Pen p, int kind)
    {
        p.F(Pal.Bone, -42, -50, 42, -50, 42, 52, -42, 52); p.N(kind switch { 0 => new Color("8cc6ec"), 1 => new Color("a7c98a"), _ => new Color("f3b48c") }, -33, -41, 33, -41, 33, 26, -33, 26);
        if (kind == 0) { p.At(0, 26, 0, .235f).N(Pal.Ink, -60, 0, -70, -100, 70, -100, 60, 0); Shade(p.At(-1, 28, 0, .2f), Pal.Ink, 0); } else if (kind == 1) p.Rose(0, -7, 23); else Bat(p.At(0, -5, 0, .32f), .4f);
        p.At(0, -50, .05f).N(new Color("f2d47a") with { A = .9f }, -15, -7, 15, -7, 15, 7, -15, 7);
    }

    /// <summary>安全屋，原点在地面中间，高约 300。</summary>
    public static void House(Pen p, float lit)
    {
        p.F(Wood, -132, 0, -132, -170, 0, -286, 132, -170, 132, 0); p.N(WoodDark, 0, 0, 0, -280, 129, -168, 129, 0);
        p.L(new Color("6b3140"), 11, -162, -148, 0, -290, 162, -148);
        p.F(Pal.Ink.Lerp(Warm, lit), -108, -146, -34, -146, -34, -82, -108, -82); p.M(Pal.Ink, 2.4f, -71, -146, -71, -82); p.M(Pal.Ink, 2.4f, -108, -114, -34, -114);
        p.F(new Color("a63c25"), 42, 0, 42, -128, 104, -128, 104, 0); p.Q(Pal.Gold, 92, -62, 5, 5);
    }

    /// <summary>礼盒，原点在底部中间，宽 90。盖子飞起来的程度 <paramref name="lid"/>。</summary>
    public static void Gift(Pen p, float lid)
    {
        p.F(Pal.Bone, -44, 0, -44, -62, 44, -62, 44, 0); p.N(Pal.WaxShade, 14, -1, 14, -61, 42, -61, 42, -1); p.N(Pal.Blood, -8, 0, -8, -62, 8, -62, 8, 0);
        var t = p.At(-20 * lid, -62 - 74 * lid, -.7f * lid); t.F(Pal.Bone, -51, 0, -51, -22, 51, -22, 51, 0); t.N(Pal.Blood, -9, 0, -9, -22, 9, -22, 9, 0);
        t.F(Pal.Blood, 0, -22, -30, -48, -34, -28); t.F(Pal.Blood, 0, -22, 30, -48, 34, -28);
    }

    /// <summary>一盒蜡烛的盒子（前面板），原点在底部中间，宽 150。</summary>
    public static void Box(Pen p)
    {
        p.F(Pal.Blood, -66, 0, -78, -70, 78, -70, 66, 0); p.N(Pal.Deep, 24, -1, 28, -69, 75, -69, 64, -1); p.F(Pal.Bone, -34, -54, 34, -54, 34, -16, -34, -16); p.Flame(0, -20, 28, 9, 1);
    }

    /// <summary>木筐，原点在底部中间。</summary>
    public static void Basket(Pen p)
    {
        p.F(WoodLit, -58, 0, -70, -66, 70, -66, 58, 0); p.N(Wood, 12, -1, 16, -65, 67, -65, 56, -1); p.M(WoodDark, 1.6f, -66, -44, 66, -44); p.M(WoodDark, 1.6f, -62, -22, 62, -22); p.F(WoodLit, -78, -64, 78, -64, 78, -82, -78, -82);
    }

    /// <summary>墓碑，原点在地面中间，高约 210。</summary>
    public static void Tomb(Pen p)
    {
        p.F(new Color("b9b3c6"), -68, 0, -68, -140, -60, -174, -38, -198, 0, -208, 38, -198, 60, -174, 68, -140, 68, 0); p.N(new Color("958fa6"), 20, -1, 20, -202, 40, -194, 58, -172, 65, -140, 65, -1);
        p.M(Pal.Ink, 4, 0, -168, 0, -96); p.M(Pal.Ink, 4, -24, -144, 24, -144);
    }

    /// <summary>三头烛台，原点在底座中间，高约 230。</summary>
    public static void Candelabra(Pen p, float time, float lit)
    {
        p.L(Pal.Gold, 5, 0, 0, 0, -170); p.L(Pal.Gold, 4, p.Arc(0, -150, 74, 66, 0, MathF.PI, 20)); p.F(Pal.Gold, -40, 2, -28, -12, 28, -12, 40, 2); p.O(Pal.Gold, 0, -84, 10, 10);
        foreach (var (x, y) in ((float, float)[])[(-74, -150), (0, -168), (74, -150)]) { p.F(Pal.Gold, x - 17, y, x + 17, y, x + 11, y + 11, x - 11, y + 11); Candle(p.At(x, y, 0, .85f), time * 11 + x, lit); }
    }

    /// <summary>放大镜，原点在镜片中心，半径 60。</summary>
    public static void Lens(Pen p)
    {
        p.L(WoodDark, 9, 52, 52, 118, 118); p.O(Pal.Gold, 0, 0, 66, 66); p.O(new Color("e6cf98"), 0, 0, 55, 55);
        p.M(new Color("4aa0b8"), 6, p.Bend(-53, 14, -14, -14, 8, 14)); p.M(new Color("4aa0b8"), 6, p.Bend(8, 14, 26, 34, 50, 18));
        p.M(WoodDark, 1.8f, -40, -30, -12, -20, 6, -38); p.Rose(22, -18, 15); p.M(Pal.Blood, 3.4f, -30, 26, -16, 40); p.M(Pal.Blood, 3.4f, -16, 26, -30, 40); p.M(Colors.White, 4, p.Arc(0, 0, 44, 44, 3.5f, 4.3f, 8));
    }

    /// <summary>王冠，原点在底边中间，宽 130。</summary>
    public static void Crown(Pen p)
    {
        p.F(Pal.Gold, -58, 0, -66, -68, -34, -34, 0, -88, 34, -34, 66, -68, 58, 0); p.N(new Color("dd8a22"), 0, -1, 0, -84, 33, -30, 63, -62, 56, -1); p.M(Pal.Ink, 1.8f, -57, -14, 57, -14);
        foreach (var (x, y) in ((float, float)[])[(-66, -72), (0, -92), (66, -72)]) p.O(Pal.Blood, x, y, 8, 8); p.O(Pal.Blood, 0, -36, 13, 16); p.Q(Pal.Rose, -4, -41, 4, 5);
    }

    /// <summary>齿轮，原点在中心。</summary>
    public static void Gear(Pen p, float r, float turn, Color c)
    {
        var g = p.At(0, 0, turn);
        for (var i = 0; i < 9; i++) { var t = g.At(0, 0, MathF.Tau * i / 9); t.F(c, r * .8f, -r * .15f, r * 1.2f, -r * .11f, r * 1.2f, r * .11f, r * .8f, r * .15f); }
        g.O(c, 0, 0, r, r); g.Q(c.Darkened(.25f), 0, 0, r * .78f, r * .78f); g.O(Pal.Ink, 0, 0, r * .34f, r * .34f); g.Q(Pal.Blood, 0, 0, r * .22f, r * .22f);
    }

    /// <summary>血袋，原点在上沿中间，高 120。</summary>
    public static void Bag(Pen p, float level, float time)
    {
        p.L(Pal.Bone, 3, 0, -24, 0, 0); p.F(Pal.Bone, -38, 0, 38, 0, 38, 96, 22, 118, -22, 118, -38, 96); var top = 14 + 84 * (1 - level);
        if (top < 90) { p.N(Pal.Blood, -33, top + MathF.Sin(time * 8) * 2, 33, top - MathF.Sin(time * 8) * 2, 33, 94, 20, 113, -20, 113, -33, 94); }
        p.M(Pal.Bone, 5, -13, 58, 13, 58); p.M(Pal.Bone, 5, 0, 45, 0, 71);
    }

    /// <summary>猫耳发箍，原点在发箍中间。<paramref name="wiggle"/> 是耳朵歪的角度。</summary>
    public static void Ears(Pen p, float wiggle)
    {
        for (var i = 0; i < 2; i++) { var e = p.At(i == 0 ? 42 : -42, -16, .16f + wiggle * (i == 0 ? 1 : -.6f), 1, i == 1); e.F(new Color("3a2a35"), -26, 4, 8, -72, 30, 10); e.N(Pal.Pink, -12, 0, 7, -48, 18, 4); }
        p.L(Pal.Gold, 4.5f, p.Arc(0, 26, 76, 46, MathF.PI + .25f, MathF.Tau - .25f, 18));
    }

    /// <summary>剪刀，原点在转轴，刀尖朝右。</summary>
    public static void Scissors(Pen p, float open)
    {
        foreach (var s in (float[])[-1, 1])
        {
            var h = p.At(0, 0, open * s); h.F(s < 0 ? Edge : Pal.Bone, -14, -7 * s, 150, -3 * s, 158, 3 * s, 140, 9 * s, -14, 9 * s);
            var g = p.At(0, 0, open * s); g.L(Pal.Gold, 5, -14, 2 * s, -48, 24 * s); g.L(Pal.Gold, 6, g.Arc(-74, 36 * s, 26, 22, 0, MathF.Tau, 24));
        }
        p.O(Pal.Gold, 0, 0, 7, 7);
    }

    /// <summary>音符，原点在左边的符头。</summary>
    public static void Note(Pen p, bool two)
    {
        p.L(Pal.Gold, 2.4f, 7, 0, 7, -42); if (two) { p.L(Pal.Gold, 2.4f, 37, -6, 37, -48); p.F(Pal.Gold, 5, -42, 39, -48, 39, -38, 5, -32); p.O(Pal.Gold, 30, -5, 9, 7); } else p.F(Pal.Gold, 7, -44, 24, -30, 22, -18, 8, -32);
        p.O(Pal.Gold, 0, 1, 9, 7);
    }

    /// <summary>吊灯，原点在灯罩下沿中间。</summary>
    public static void Lamp(Pen p) { p.L(Pal.Ink, 2, 0, -46, 0, -700); p.F(new Color("44705d"), -62, 0, -26, -44, 26, -44, 62, 0); p.N(new Color("2c4c40"), 8, -1, 8, -43, 25, -43, 58, -1); }

    /// <summary>一滴血，原点在圆头中心，尖朝上。</summary>
    public static void Blob(Pen p, float r, Color? c = null)
    {
        var up = p.D(MathF.PI / 2); var at = p.P(0, 0); r *= p.S; if (r < 1.5f) return; var col = (c ?? Pal.Blood) with { A = p.A };
        p.K.Drop(at, up, r, 1.95f, Pal.Ink with { A = p.A }, p.Line); p.K.Drop(at, up, r, 1.95f, col); p.K.Oval(at + new Vector2(-.36f, -.05f) * r, r * .17f, r * .36f, Pal.Rose with { A = p.A }); p.K.Oval(at + new Vector2(-.3f, -.3f) * r, r * .12f, r * .14f, Pal.Bone with { A = p.A });
    }

    /// <summary>对话气泡，原点在尖角。</summary>
    public static void Bubble(Pen p) { p.F(Pal.Bone, 0, 0, -8, -14, -30, -14, -30, -44, 34, -44, 34, -14, 8, -14); p.M(Pal.Blood, 1.8f, -20, -34, 22, -34); p.M(Pal.Blood, 1.8f, -20, -25, 8, -25); }

    /// <summary>背后的圆盘和光芒，像卡图的底。原点在中心。</summary>
    public static void Disc(Pen p, float r, Color dark, Color light, float turn, int rays = 12)
    {
        if (r < 4) return;
        p.O(dark, 0, 0, r, r);
        for (var i = 0; i < rays; i++)
        {
            var a = turn + MathF.Tau * i / rays; var w = MathF.PI / rays * .5f; Span<float> f = stackalloc float[12]; f[0] = f[1] = 0;
            for (var j = 0; j < 5; j++) { var d = Stage.Dir(a - w + w * 2 * j / 4) * (r - 1); (f[2 + j * 2], f[3 + j * 2]) = (d.X, d.Y); }
            p.N(light, f);
        }
    }
}
