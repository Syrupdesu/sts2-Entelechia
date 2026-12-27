using V2 = System.Numerics.Vector2;

namespace Entelechia.Character;

/// <summary>自己画的 Q 版小人：零件由 tools/parts.py 生成，这里按关节姿势拼起来，任意时刻都能算，不限帧数。</summary>
/// <remarks>
/// 不依赖游戏和 Godot，tools/spinebake 也编译它，用来离线看动作。
/// 单位和卡面画具一致：身体从脖子（原点）往下，头在 (0,-66)；世界坐标以两脚之间的地面为原点，y 向下。
/// </remarks>
internal sealed class Chibi
{
    /// <summary>每单位多少像素，让她和方舟小人一样高。</summary>
    public const float Size = .74f;
    private const float Neck = -214;

    private readonly record struct Part(float X, float Y, float W, float H, float Left, float Top, float K);

    /// <summary>一组三角形。顶点是世界坐标（已乘 <see cref="Size"/>），贴图坐标是像素。</summary>
    public sealed class Mesh
    {
        public readonly List<V2> Points = [], Uvs = []; public readonly List<float> Alpha = []; public readonly List<int> Indices = [];
        public void Clear() { Points.Clear(); Uvs.Clear(); Alpha.Clear(); Indices.Clear(); }
    }

    /// <summary>一个姿势。手腕相对身体，脚踝在世界里（身体起伏时脚不会滑）。弯曲方向 -1..1，角度都是度。</summary>
    private readonly record struct Pose()
    {
        public V2 Body { get; init; }
        public float Lean { get; init; }                                  // 绕胯部倾斜
        public float Head { get; init; }
        public float Turn { get; init; } = .35f;                          // 脸朝右
        public float Look { get; init; }                                  // 抬头为负
        public V2 L { get; init; } = new(-80, 58);
        public V2 R { get; init; } = new(62, 88);
        public float LBend { get; init; } = 1;
        public float RBend { get; init; } = -1;
        public float LHand { get; init; }
        public float RHand { get; init; }
        public V2 LFoot { get; init; } = new(-24, -32);
        public V2 RFoot { get; init; } = new(24, -32);
        public float LKnee { get; init; } = .5f;
        public float RKnee { get; init; } = -.5f;
        public float LToe { get; init; }
        public float RToe { get; init; }
        public float Wind { get; init; }
        public float Blade { get; init; } = -9;                              // 镰刀角度，0 是刀在上、刃朝右
        public float Grip { get; init; } = 106;                           // 握在柄的哪里
        public float Drop { get; init; }                                  // 1 表示脱手，落在 Fallen
        public float Slash { get; init; }                                 // 刀光浓淡
        public float SlashAt { get; init; }
        public V2 Bat { get; init; } = new(-420, -420);
        public float Flap { get; init; } = 1;                             // 1 在飞，0 收起翅膀
        public float Candle { get; init; }                                // 右手的蜡烛
        public float Flame { get; init; }
        // 不插值，到了这一帧就换
        public string Eyes { get; init; } = "open";
        public string Mouth { get; init; } = "smile";
        public string LGrip { get; init; } = "fist";
        public string RGrip { get; init; } = "fist";
        public bool Scythe { get; init; } = true;
        public bool Reach { get; init; }                                  // 右手在头前面
        public bool Front { get; init; }                                  // 镰刀在身前

        public static Pose Mix(in Pose a, in Pose b, float t)
        {
            float F(float x, float y) => x + (y - x) * t; V2 P(V2 x, V2 y) => V2.Lerp(x, y, t);
            return a with
            {
                Body = P(a.Body, b.Body), Lean = F(a.Lean, b.Lean), Head = F(a.Head, b.Head), Turn = F(a.Turn, b.Turn), Look = F(a.Look, b.Look),
                L = P(a.L, b.L), R = P(a.R, b.R), LBend = F(a.LBend, b.LBend), RBend = F(a.RBend, b.RBend), LHand = F(a.LHand, b.LHand), RHand = F(a.RHand, b.RHand),
                LFoot = P(a.LFoot, b.LFoot), RFoot = P(a.RFoot, b.RFoot), LKnee = F(a.LKnee, b.LKnee), RKnee = F(a.RKnee, b.RKnee), LToe = F(a.LToe, b.LToe), RToe = F(a.RToe, b.RToe),
                Wind = F(a.Wind, b.Wind), Blade = F(a.Blade, b.Blade), Grip = F(a.Grip, b.Grip), Drop = F(a.Drop, b.Drop), Slash = F(a.Slash, b.Slash), SlashAt = F(a.SlashAt, b.SlashAt),
                Bat = P(a.Bat, b.Bat), Flap = F(a.Flap, b.Flap), Candle = F(a.Candle, b.Candle), Flame = F(a.Flame, b.Flame),
            };
        }
    }

    private enum Ease { Soft, Fast, Slow, Even }   // 缓入缓出、先快后慢、先慢后快、匀速
    private readonly record struct Key(float At, Pose Pose, Ease Ease = Ease.Soft);

    // ───────── 动作。普攻在 0.2 秒挥中，和游戏结算伤害的时间一致 ─────────
    private static readonly Pose Rest = new();
    private static readonly Pose Stroll = Rest with { Scythe = false, L = new(-58, 88), Turn = .45f };
    private static readonly Pose Seat = Rest with
    {
        Scythe = false, Body = new(0, 58), L = new(-68, 72), LGrip = "open", LHand = 24, R = new(104, 34), RBend = .55f, RGrip = "open", RHand = -20, Reach = true, Turn = .6f, Head = 4,
        LFoot = new(-34, -30), RFoot = new(36, -30), LKnee = .3f, RKnee = -.3f, LToe = 14, RToe = -14, Bat = new(142, -176), Flap = .12f,
    };
    private static readonly Pose Perch = Stroll with { Body = new(0, 5), R = new(104, 20), RBend = .55f, RGrip = "open", RHand = -20, Reach = true, Turn = .7f, Head = 3, Bat = new(142, -240), Flap = .1f, Eyes = "happy", Mouth = "open" };
    private static readonly Pose Strike = Rest with { Body = new(26, 14), Lean = 13, Head = -4, Turn = .7f, L = new(58, 18), LBend = -.4f, R = new(-52, 62), RBend = -.6f, RFoot = new(52, -32), LFoot = new(-40, -32), LToe = 14, Wind = -.75f, Blade = 84, Grip = 96, Front = true, Eyes = "angry", Mouth = "yell" };
    private static readonly Pose Slump = Rest with { Body = new(-6, 92), Lean = -4, Head = 17, Look = .8f, Turn = .2f, L = new(-56, 78), R = new(50, 82), LGrip = "open", RGrip = "open", LHand = -30, RHand = 30, LFoot = new(-92, -20), RFoot = new(94, -20), LKnee = .25f, RKnee = -.25f, LToe = 74, RToe = -74, Blade = -50, Drop = 1, Eyes = "calm", Mouth = "wobble" };

    private static readonly Dictionary<string, Key[]> Moves = new()
    {
        ["Idle"] = [new(0, Rest), new(1, Rest with { Body = new(0, 5), Head = 1.5f, L = new(-80, 55), Blade = -10, R = new(64, 84) }), new(1.72f, Rest with { Body = new(0, 1), Blade = -9.2f, Eyes = "calm" }), new(1.84f, Rest), new(2, Rest)],
        ["Attack"] =
        [
            new(0, Rest with { Eyes = "angry", Mouth = "smirk" }, Ease.Fast),
            new(.11f, Rest with { Body = new(-14, 8), Lean = -10, Head = 3, L = new(-94, -26), LBend = .35f, R = new(46, 40), Wind = .3f, Blade = -48, Grip = 60, Eyes = "angry", Mouth = "smirk", Front = true, SlashAt = -30 }, Ease.Slow),
            new(.2f, Strike with { Slash = 1, SlashAt = 0 }, Ease.Fast),
            new(.42f, Strike with { Blade = 93, Body = new(30, 18), Wind = -1, SlashAt = 20 }),
            new(.66f, Strike with { Blade = 90, Wind = -.3f, SlashAt = 20, Eyes = "open", Mouth = "smile" }),
            new(.9f, Rest with { Body = new(4, 6), L = new(-72, 46), Blade = 6, Wind = .25f }),
            new(1.13f, Rest),
        ],
        ["Cast"] =
        [
            new(0, Rest, Ease.Fast),
            new(.24f, Rest with { Body = new(0, 8), Head = -3, R = new(92, -6), RHand = -20, RBend = .5f, RGrip = "open", Reach = true, Turn = .6f, Wind = .5f, Flame = .2f, Mouth = "open" }, Ease.Fast),
            new(.42f, Rest with { Body = new(0, -5), Head = -5, R = new(100, -24), RHand = -34, RBend = .5f, RGrip = "open", Reach = true, Turn = .6f, Wind = .8f, Flame = 1.25f, Mouth = "open" }),
            new(.68f, Rest with { Body = new(0, -2), Head = -4, R = new(98, -18), RHand = -30, RBend = .5f, RGrip = "open", Reach = true, Turn = .6f, Wind = .5f, Flame = 1, Mouth = "open" }),
            new(.96f, Rest),
        ],
        ["PowerUp"] =
        [
            new(0, Rest, Ease.Fast),
            new(.2f, Rest with { Body = new(0, 20), Head = 6, Look = .5f, L = new(-74, 66), R = new(44, 58), LKnee = 1, RKnee = -1, Eyes = "calm", Mouth = "smirk", Blade = -4 }, Ease.Slow),
            new(.4f, Rest with { Body = new(0, -14), Head = -6, Look = -.5f, L = new(-94, -34), LBend = .35f, R = new(80, 24), RHand = -20, RGrip = "open", Wind = 1, Blade = -10, Eyes = "glow", Mouth = "smirk" }),
            new(.82f, Rest with { Body = new(0, -8), Head = -4, Look = -.4f, L = new(-94, -28), LBend = .35f, R = new(82, 30), RHand = -20, RGrip = "open", Wind = .6f, Blade = -6, Eyes = "glow", Mouth = "smirk" }),
            new(1.13f, Rest),
        ],
        ["Hit"] =
        [
            new(0, Rest with { Eyes = "shut", Mouth = "wobble" }, Ease.Fast),
            new(.08f, Rest with { Body = new(-20, 6), Lean = -11, Head = -8, L = new(-90, 50), R = new(84, 44), RGrip = "open", Wind = .9f, Blade = -20, Eyes = "shut", Mouth = "wobble" }),
            new(.3f, Rest with { Body = new(-3, 1), Lean = -1, Blade = -10, Eyes = "shut", Mouth = "wobble" }),
        ],
        ["Die"] =
        [
            new(0, Rest with { Eyes = "shut", Mouth = "wobble" }, Ease.Fast),
            new(.18f, Rest with { Body = new(-22, 4), Lean = -12, Head = -10, L = new(-92, 40), R = new(80, 30), RGrip = "open", Wind = .8f, Blade = -24, Eyes = "shut", Mouth = "wobble" }),
            new(.4f, Rest with { Body = new(-14, 34), Lean = -5, Head = 4, L = new(-80, 50), R = new(70, 60), LGrip = "open", RGrip = "open", LKnee = 1, RKnee = -1, Blade = -50, Drop = .25f, Eyes = "calm", Mouth = "wobble" }, Ease.Slow),
            new(.72f, Slump with { Body = new(-6, 98), Head = 20, Wind = -.5f }),
            new(.88f, Slump with { Body = new(-6, 88), Head = 14, Wind = .2f }),
            new(1, Slump),
        ],
        // 坐着逗蝙蝠，两只脚轮流晃
        ["Sit"] =
        [
            new(0, Seat), new(.8f, Seat with { Body = new(0, 61), RFoot = new(46, -44), RToe = -34, Head = 6, R = new(104, 31) }), new(1.5f, Seat with { LFoot = new(-44, -44), LToe = 34, Eyes = "happy", Mouth = "open", R = new(105, 24), Bat = new(143, -186) }),
            new(2.3f, Seat with { Body = new(0, 61), RFoot = new(46, -42), RToe = -32, Eyes = "happy", Mouth = "open", R = new(104, 31), Head = 8 }), new(2.7f, Seat with { LFoot = new(-42, -42), LToe = 30 }),
            new(3.4f, Seat with { Body = new(0, 60), R = new(104, 32), Eyes = "calm" }), new(3.52f, Seat with { Body = new(0, 60), R = new(104, 32) }), new(4, Seat),
        ],
        ["Relax"] =
        [
            new(0, Stroll), new(.9f, Stroll with { Body = new(0, 5), Head = 2 }), new(1.7f, Stroll with { Body = new(0, 1), Turn = .7f, Head = 5, Eyes = "calm" }), new(1.82f, Stroll with { Body = new(0, 1), Turn = .75f, Head = 5 }),
            new(2.7f, Stroll with { Body = new(0, 5), Turn = .1f, Head = -3 }), new(3.3f, Stroll with { Body = new(0, 2), Turn = .3f, Eyes = "calm" }), new(3.42f, Stroll with { Body = new(0, 2) }), new(4, Stroll),
        ],
        // 蝙蝠从右上飞来，落在手上，再飞走
        ["Interact"] =
        [
            new(0, Stroll with { Reach = true, Bat = new(330, -430) }), new(.8f, Perch with { Body = new(0, 0), R = new(100, 18), Head = -4, Look = -.4f, Mouth = "open", Bat = new(182, -310), Flap = 1 }),
            new(1.2f, Perch), new(1.8f, Perch with { Body = new(0, 1), R = new(105, 10), Head = 7, Bat = new(143, -246) }), new(2.5f, Perch with { Eyes = "open", Mouth = "smile" }),
            new(2.9f, Perch with { Body = new(0, 0), R = new(102, -4), Head = -4, Look = -.4f, Eyes = "open", Mouth = "smile", Bat = new(176, -320), Flap = 1 }), new(3.667f, Stroll with { Reach = true, Bat = new(330, -450) }),
        ],
        // 挑蜡烛：举起来看，点着，满意，再收好
        ["Special"] =
        [
            new(0, Stroll), new(.9f, Stroll with { Body = new(4, 16), Lean = 7, R = new(90, 60), Turn = .8f, Head = 6, Look = .6f }), new(1.2f, Stroll with { Body = new(4, 16), Lean = 7, R = new(90, 60), Turn = .8f, Head = 6, Look = .6f, Candle = 1 }),
            new(2.1f, Stroll with { Reach = true, RBend = .6f, R = new(96, 16), RHand = 0, Turn = .8f, Head = 5, Candle = 1 }), new(3, Stroll with { Body = new(0, 5), Reach = true, RBend = .6f, R = new(96, 12), Turn = .8f, Head = -5, Candle = 1 }), new(3.7f, Stroll with { Reach = true, RBend = .6f, R = new(96, 16), Turn = .8f, Head = 6, Candle = 1 }),
            new(4.1f, Stroll with { Reach = true, RBend = .6f, R = new(96, 16), Turn = .8f, Head = 6, L = new(26, 26), LBend = .6f, LGrip = "point", Candle = 1, Mouth = "o" }), new(4.5f, Stroll with { Reach = true, RBend = .6f, R = new(96, 16), Turn = .8f, Head = 4, L = new(-50, 70), Candle = 1, Flame = 1.2f, Eyes = "happy", Mouth = "open" }),
            new(5.4f, Stroll with { Body = new(0, 5), Reach = true, RBend = .6f, R = new(98, 6), Turn = .7f, Head = 8, Candle = 1, Flame = 1, Eyes = "happy", Mouth = "open" }), new(6.3f, Stroll with { Reach = true, RBend = .6f, R = new(96, 16), Turn = .7f, Head = -4, Candle = 1, Flame = 1, Eyes = "happy" }),
            new(7.2f, Stroll with { Body = new(0, 5), Reach = true, RBend = .6f, R = new(96, 12), Turn = .7f, Head = 3, Candle = 1, Flame = 1 }), new(7.8f, Stroll with { Reach = true, RBend = .6f, R = new(90, 16), Turn = .8f, Head = 9, Look = .4f, Candle = 1, Flame = 1, Mouth = "o" }),
            new(8.1f, Stroll with { Reach = true, RBend = .6f, R = new(90, 16), Turn = .8f, Head = 10, Look = .4f, Candle = 1, Mouth = "o" }), new(8.9f, Stroll with { Body = new(0, 3), R = new(40, 58), Turn = .5f, Head = 4, Candle = 1 }),
            new(9.5f, Stroll with { R = new(40, 74), Turn = .4f }), new(10.8333f, Stroll),
        ],
    };

    private static Pose At(string name, float t)
    {
        var keys = Moves[name]; var i = 0;
        while (i < keys.Length - 2 && t >= keys[i + 1].At) i++;
        var (a, b) = (keys[i], keys[i + 1]); var f = Math.Clamp((t - a.At) / (b.At - a.At), 0, 1);
        if (t >= b.At) return b.Pose;
        f = a.Ease switch { Ease.Fast => 1 - (1 - f) * (1 - f), Ease.Slow => f * f, Ease.Even => f, _ => f * f * (3 - 2 * f) };
        return Pose.Mix(a.Pose, b.Pose, f);
    }

    /// <summary>有这个动作的名字吗。</summary>
    public static bool Has(string name) => Moves.ContainsKey(name);

    // ───────── 拼装 ─────────
    private readonly Dictionary<string, Part> _parts = [];
    private Mesh _m = new();

    public Chibi(string table, float pixels = 2)
    {
        foreach (var l in table.Split('\n'))
            if (l.Trim().Split(' ') is { Length: 7 } w) { float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); _parts[w[0]] = new(N(1), N(2), N(3), N(4), N(5), N(6), pixels); }
    }

    /// <summary>二维变换：先缩放（可翻转），再旋转，再平移。</summary>
    private readonly record struct Place(V2 At, float Turn = 0, float Sx = 1, float Sy = 1)
    {
        public V2 On(V2 p) { var (s, c) = MathF.SinCos(Turn * MathF.PI / 180); p = new(p.X * Sx, p.Y * Sy); return At + new V2(p.X * c - p.Y * s, p.X * s + p.Y * c); }
        public Place Then(Place child) => new(On(child.At), Turn + child.Turn, Sx * child.Sx, Sy * child.Sy); // 只有最外层会翻转
    }

    private void Put(string name, Place at, float alpha = 1, Func<V2, V2>? bend = null, int rows = 1)
    {
        if (alpha <= .004f) return;
        var p = _parts[name]; var start = _m.Points.Count; var (wide, tall) = (p.W / p.K, p.H / p.K);
        for (var i = 0; i <= rows; i++)
            for (var j = 0; j < 2; j++)
            {
                var (u, v) = ((float)j, i / (float)rows); var q = new V2(p.Left + wide * u, p.Top + tall * v);
                var w = at.On(bend != null ? bend(q) : q); if (bend != null) w.Y = MathF.Min(w.Y, -1); // 坐在地上时外套摊开，不陷进地里
                Vertex(w, new(p.X + p.W * u, p.Y + p.H * v), alpha);
            }
        Strip(start, rows);
    }

    private void Vertex(V2 at, V2 uv, float alpha) { _m.Points.Add(at * Size); _m.Uvs.Add(uv); _m.Alpha.Add(alpha); }
    private void Strip(int start, int rows) { for (var i = 0; i < rows; i++) { var s = start + i * 2; _m.Indices.AddRange([s, s + 1, s + 2, s + 1, s + 3, s + 2]); } }

    /// <summary>把横着画的直条顺着三个关节弯过去。</summary>
    private void Limb(string name, V2 a, V2 mid, V2 c, float length, bool flip)
    {
        const int N = 12; var p = _parts[name]; var start = _m.Points.Count; var b = 2 * mid - (a + c) / 2; var half = -p.Top;
        for (var i = 0; i <= N; i++)
        {
            // 两头多出来的墨线沿切线直着延伸
            var x = p.Left + p.W / p.K * i / N; var t = Math.Clamp(x / length, 0, 1); var over = x < 0 ? x : Math.Max(0, x - length);
            var at = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c; var d = V2.Normalize(2 * (1 - t) * (b - a) + 2 * t * (c - b)); var n = new V2(-d.Y, d.X); at += d * over;
            var u = p.X + p.W * i / N;
            Vertex(at - n * half, new(u, flip ? p.Y + p.H : p.Y), 1); Vertex(at + n * half, new(u, flip ? p.Y : p.Y + p.H), 1);
        }
        Strip(start, N);
    }

    private static V2 Joint(V2 a, V2 c, float upper, float bend)
    {
        var d = c - a; var len = d.Length(); if (len < 1) return a + new V2(bend * upper, 0);
        return (a + c) / 2 + new V2(-d.Y, d.X) / len * MathF.Sqrt(Math.Max(0, upper * upper - len * len / 4)) * bend;
    }
    private static float Angle(V2 d) => MathF.Atan2(d.Y, d.X) * 180 / MathF.PI;

    /// <summary>算出某个动作在某一刻的画面。</summary>
    /// <param name="clock">一直走的时间，用来扇翅膀、晃火苗。</param>
    public Mesh Draw(string name, float time, float clock)
    {
        _m.Clear(); var p = At(name, time);
        var sway = MathF.Sin(clock * MathF.PI) * .06f; var wind = p.Wind + sway;
        var hip = new V2(p.Body.X, p.Body.Y + Neck + 100); var body = new Place(new Place(hip, p.Lean).On(new(0, -100)), p.Lean);
        var head = body.Then(new(new(0, 0), p.Head)).Then(new(new(0, -66)));
        V2 Coat(V2 q) { var k = Math.Clamp((q.Y - 6) / 140, 0, 1.2f); return new(q.X + wind * 74 * MathF.Pow(k, 1.3f), q.Y - MathF.Abs(wind) * 14 * k); }
        V2 Hair(V2 q) { var k = Math.Clamp((q.Y + 10) / 114, 0, 1.2f); return new(q.X - (wind * -26 + p.Head * .5f) * k * k, q.Y - MathF.Abs(wind) * 9 * k); }

        var (lw, rw) = (body.On(p.L), body.On(p.R)); var (ls, rs) = (body.On(new(-34, 16)), body.On(new(34, 16)));
        var (le, re) = (Joint(ls, lw, 44, p.LBend), Joint(rs, rw, 44, p.RBend)); var (la, ra) = (Angle(2 * (lw - le) - (lw - ls) / 2), Angle(2 * (rw - re) - (rw - rs) / 2));
        V2 Palm(V2 w, float a) { var (s, c) = MathF.SinCos(a * MathF.PI / 180); return w + new V2(c, s) * 18; }
        var (lp, rp) = (Palm(lw, la), Palm(rw, ra));

        // 镰刀：握在左手；脱手后倒在身后的地上，刀刃朝上
        const float Big = 1.06f; var held = new Place(new Place(lp, p.Blade).On(new(0, -p.Grip * Big)), p.Blade); var fallen = new Place(new(46, -16), -93);
        var scythe = new Place(V2.Lerp(held.At, fallen.At, p.Drop), held.Turn + (fallen.Turn - held.Turn) * p.Drop, Big, Big); var inFront = p.Front;

        if (p.Scythe && !inFront) Put("scythe", scythe);
        Put("coat", body, 1, Coat, 8);
        var seated = p.Drop > .5f || name == "Sit"; if (!seated) Legs(); // 坐着时腿伸在身前
        Put("suit", body);
        Put("flap_l", body, 1, Coat, 8); Put("flap_r", body, 1, Coat, 8);
        if (seated) Legs();
        if (p.Slash > 0) Put("slash", new(hip + new V2(10, -96), p.SlashAt, .84f, .84f), p.Slash);

        // 头
        var t = p.Turn * 20; var u = p.Look * 12;
        void Face(string part, float x, float y) => Put(part, head.Then(new(new(x, y))));
        if (!p.Front && !p.Reach) RightArm();
        Put("hair", head, 1, Hair, 6); Face("ear_l", -t * .5f, 0); Face("ear_r", -t * .5f, 0); Face("face", 0, 0); Face("mouth_" + p.Mouth, 2 + t * 1.15f, 42 + u); Face("eyes_" + p.Eyes, t, u);
        Face("bangs", 0, 0); Face("hat", t * .3f, u * .5f);

        if (p.Front || p.Reach) RightArm();
        if (p.Scythe && inFront) Put("scythe", scythe);
        Limb("sleeve", ls, le, lw, 90, false); Put("hand_" + p.LGrip, new(Tip(lw, la), la + p.LHand), 1);

        // 蝙蝠、火苗
        if (p.Bat.X > -400)
        {
            var beat = MathF.Sin(clock * 21); var bob = p.Flap * MathF.Cos(clock * 21) * 5; var bat = new Place(p.Bat + new V2(0, bob - 6), 0, .5f, .5f);
            var raise = p.Flap * beat * 34 + (1 - p.Flap) * 52; var fold = .45f + .55f * p.Flap;
            foreach (var q in new[] { -1, 1 }) Put("wing", new(bat.At + new V2(q * 6, 6), q * (raise - 8), q * .5f * fold, .5f));
            Put(p.Flap < .5f && p.Eyes == "happy" ? "bat_happy" : "bat", bat);
        }
        Sparks(name, time, hip);
        return _m;

        V2 Tip(V2 w, float a) { var (s, c) = MathF.SinCos(a * MathF.PI / 180); return w + new V2(c, s) * 9; }
        void Legs()
        {
            foreach (var (h, foot, knee, toe, q) in new[] { (new V2(-15, 100), p.LFoot, p.LKnee, p.LToe, -1), (new V2(15, 100), p.RFoot, p.RKnee, p.RToe, 1) })
            {
                var from = body.On(h); var bend = Joint(from, foot, 42, knee); Limb("leg", from, bend, foot, 83, false);
                Put("foot", new(foot, toe, q, 1));
            }
        }
        void RightArm()
        {
            var at = rp + new V2(0, 6);
            if (p.Candle > 0) { Put("candle", new(at + new V2(2, 4), 4, p.Candle * 1.25f, p.Candle * 1.25f), p.Candle); at += new V2(4, -58); }
            Put("hand_" + p.RGrip, new(Tip(rw, ra), ra + p.RHand)); Limb("sleeve", rs, re, rw, 90, true);
            if (p.Flame > 0) { var f = p.Flame * (.62f + .05f * MathF.Sin(clock * 13)); Put("flame", new(at + new V2(p.Candle > 0 ? 0 : 8, p.Candle > 0 ? -28 : -34), 3 * MathF.Sin(clock * 9), f, f * (1 + .07f * MathF.Sin(clock * 17))), Math.Min(1, p.Flame * 2)); }
        }
    }

    /// <summary>花瓣和星光，跟着动作放一次。</summary>
    private void Sparks(string name, float time, V2 hip)
    {
        var (from, part, count, at, far) = name switch
        {
            "Attack" => (.18f, "petal", 7, new V2(150, -40), 120f), "Cast" => (.3f, "spark", 6, new V2(110, -170), 90f), "PowerUp" => (.34f, "petal", 12, new V2(0, -40), 210f), "Hit" => (.02f, "drop", 4, new V2(20, -50), 95f), _ => (0, "", 0, default, 0f),
        };
        var age = (time - from) / (name == "Hit" ? .3f : .62f); if (count == 0 || age is < 0 or >= 1) return;
        for (var i = 0; i < count; i++)
        {
            var a = i * 2.4f + (name == "Attack" ? -.6f : 0); var out_ = far * (.55f + .45f * (i * 37 % 10) / 10f) * (1 - (1 - age) * (1 - age)); var s = (part == "drop" ? .22f : .45f) * (1 + .4f * (i % 3)) * (1 - age * .4f);
            Put(part, new(hip + at + new V2(MathF.Cos(a) * out_, MathF.Sin(a) * out_ * .8f + 40 * age * age), i * 67 + age * 160, s, s), Math.Clamp((1 - age) * 2.2f, 0, 1));
        }
    }

    /// <summary>腰的位置（像素，脚底为原点），给动效模组定位用。</summary>
    public static V2 Waist(string name, float time) { var p = At(name, time); return new V2(p.Body.X, p.Body.Y + Neck + 72) * Size; }
}
