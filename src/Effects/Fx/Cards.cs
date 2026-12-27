namespace EntelechiaFX;

/// <summary>六足践踏落在一名敌人脚下：尖角的爆点、裂纹、往两边滚的尘土。</summary>
internal sealed class Stomp : Fx
{
    /// <summary>脚底（屏幕坐标）和敌人的宽。</summary>
    public required Vector2 At;
    public float Width = 200, Power = 1;
    private readonly Vector2[] _star = new Vector2[18];
    private (float X, float R, float Turn)[] _bursts = [];
    private Vector2 _at;

    public override void Start()
    {
        _at = L(At); var w = Math.Clamp(Width * .42f, 70, 170);
        _bursts = [(-w, 46, Stage.R(0, 1)), (w, 46, Stage.R(0, 1)), (Stage.R(-12, 12), 66, Stage.R(0, 1))];
    }
    public override void Step(float dt) { if (Age > .5f) Done = true; }

    protected override void Paint(Ink k)
    {
        // 地裂
        var crack = 1 - Ease.Span(Age, .08f, .26f);
        for (var i = 0; i < 6; i++)
        {
            var a = i / 5f * MathF.PI; var d = new Vector2(MathF.Cos(a), MathF.Sin(a) * .09f); var len = (120 + 30 * (i * 7 % 3)) * Ease.Out(Age / .07f) * Power;
            k.Needle(_at + d * len * .5f + new Vector2(0, 2), d.Normalized(), len * .5f, 5.5f * crack, Pal.Ink);
        }
        // 尘土贴着地往两边滚
        for (var i = 0; i < 8; i++)
        {
            var side = i % 2 == 0 ? 1 : -1; var t = Ease.Clamp(Age / (.36f + .03f * i)); var go = Ease.Out(t); var r = (15 + i % 3 * 5) * MathF.Sin(MathF.Min(1, t * 1.25f + .12f) * MathF.PI) * Power;
            if (r < 1) continue; var p = _at + new Vector2(side * (40 + (90 + i * 17) * go), -8 - (i % 3) * 13 * go);
            k.Oval(p, r * 1.25f, r, Pal.Ink, 2.4f); k.Oval(p, r * 1.25f, r, Pal.WaxShade); k.Oval(p + new Vector2(-.2f, -.25f) * r, r * .85f, r * .6f, Pal.Wax);
        }
        foreach (var (x, r, turn) in _bursts)
        {
            var open = Ease.Back(Age / .07f); var close = 1 - Ease.Span(Age, .12f, .24f); var s = r * open * close * Power; if (s < 4) continue;
            for (var i = 0; i < _star.Length; i++) { var d = Stage.Dir(turn + MathF.Tau * i / _star.Length); _star[i] = _at + new Vector2(x, -4) + new Vector2(d.X, d.Y * .72f) * s * (i % 2 == 0 ? 1 + .22f * (i / 2 % 3) : .5f); }
            k.Fill(_star, Pal.Ink, 4); k.Fill(_star, Pal.Gold);
            for (var i = 0; i < _star.Length; i++) _star[i] = _star[i].Lerp(_at + new Vector2(x, -4), .4f);
            k.Fill(_star, Pal.Cream);
        }
    }
}

/// <summary>镰抵咽喉：镰刃从下方滑进来，停在喉前；刃上星光一闪，抵住片刻才收走。</summary>
internal sealed class Throat : Fx
{
    /// <summary>喉咙（屏幕坐标）。</summary>
    public required Vector2 At;
    public required float Lead;
    private readonly List<Vector2> _arc = [];
    private Vector2 _at;
    private bool _rang;
    private const float Hold = .55f, Out = .16f;

    public override void Start() => _at = L(At);
    public override void Step(float dt)
    {
        if (!_rang && Age >= Lead) { _rang = true; Sound.Play("glint", .9f); }
        if (Age > Lead + Hold + Out) Done = true;
    }

    protected override void Paint(Ink k)
    {
        var t = Age - Lead; var come = Ease.Out(Age / Math.Max(.03f, Lead)); var go = Ease.In(Ease.Span(t, Hold, Hold + Out));
        // 停下时微微往前送一点，再贴住
        var press = t < 0 ? 0 : 16 * MathF.Exp(-t * 14) * MathF.Cos(t * 30); var slide = new Vector2(-1, .52f) * (420 * (1 - come) + 330 * go) + new Vector2(press, -press * .5f);
        var a = 1 - Ease.Span(t, Hold + Out * .3f, Hold + Out); var tip = _at + slide + new Vector2(66, -58); var root = _at + slide + new Vector2(-350, 118); var mid = _at + slide + new Vector2(-70, 122);
        _arc.Clear(); for (var i = 0; i <= 30; i++) { var u = i / 30f; _arc.Add(root.Lerp(mid, u).Lerp(mid.Lerp(tip, u), u)); }
        float Up(float u) => 34 * MathF.Pow(1 - u, .55f) * (.72f + .28f * u); float Low(float u) => 25 * MathF.Pow(1 - u, .6f);
        k.Band(_arc, Up, Low, Pal.Ink with { A = a }, 5); k.Band(_arc, Up, Low, new Color("37303f") with { A = a });
        k.Band(_arc, Up, u => 5 * (1 - u), new Color("d9d2e6") with { A = a }); k.Band(_arc, Up, u => -Up(u) * .42f, Pal.Bone with { A = a });
        if (t < 0) return;
        var shine = Ease.Back(t / .1f) * (1 - Ease.Span(t, .2f, .42f)); if (shine < .03f) return; var p = _arc[19] - new Vector2(0, 12);
        k.Star(p, 74 * shine, t * .7f, Pal.Ink, 4 * shine); k.Star(p, 74 * shine, t * .7f, Pal.Cream); k.Star(p, 34 * shine, t * .7f + .4f, Colors.White);
    }
}

/// <summary>血流成河：每一击从她脚下推出一道血浪，漫过敌人；一击比一击高，打完退去。</summary>
internal sealed class Flood
{
    private readonly Body _back, _front;
    private readonly List<(float From, float Age, float Lead, float Big)> _crests = [];
    private readonly Drops _drops = new();
    private float _level, _goal, _end = -1, _time;
    private readonly Vector2 _feet; private readonly float _far, _center;

    public Flood(Vector2 feet, Vector2 center, float half)
    {
        (_feet, _center, _far) = (feet, center.X, center.X + half + 260);
        _back = new Body(this, false); _front = new Body(this, true);
        Stage.Play(_back, back: true); Stage.Play(_front);
    }

    public void Push(int index, float lead) { _goal = Math.Min(1, .4f + .15f * index); _crests.Add((_feet.X - 40, 0, Math.Max(.1f, lead), Math.Min(1.7f, 1 + .16f * index))); Sound.Play("surge", Math.Min(.8f, .6f + .05f * index), .08f); }
    /// <summary>浪打在敌人身上，溅起一片。</summary>
    public void Break(Vector2 at, float floor) => _drops.Spray(_front.In(at + new Vector2(0, 20)), -MathF.PI / 2 + .3f, .9f, 7, 720, 9, _front.In(new Vector2(at.X, floor)).Y);
    public void End() { if (_end < 0) _end = _time; }

    private bool Step(float dt)
    {
        _time += dt; _drops.Step(dt); if (_time > 14) End();
        _level = Mathf.Lerp(_level, _end >= 0 && _time > _end + .05f ? 0 : _goal, 1 - MathF.Exp(-(_end >= 0 ? 6.5f : 9) * dt));
        for (var i = _crests.Count - 1; i >= 0; i--) { var c = _crests[i]; c.Age += dt; _crests[i] = c; if (c.Age > c.Lead + .55f) _crests.RemoveAt(i); }
        return _end >= 0 && _level < .015f && _crests.Count == 0 && !_drops.Any;
    }

    private float Where((float From, float Age, float Lead, float Big) c) => c.Age < c.Lead ? Mathf.Lerp(c.From, _center, c.Age / c.Lead) : _center + (_far - _center + 200) * Ease.Out((c.Age - c.Lead) / .6f);

    /// <summary>某处水面有多高（屏幕坐标里的像素）。</summary>
    private float Height(float x)
    {
        var edge = Ease.InOut(Ease.Span(x, _feet.X - 30, _feet.X + 200)) * (1 - Ease.InOut(Ease.Span(x, _far - 60, _far + 160)));
        var h = _level * (34 + 9 * MathF.Sin(x * .021f - _time * 9) + 5 * MathF.Sin(x * .043f - _time * 13)) * edge;
        var crest = 0f;
        foreach (var c in _crests)
        {
            // 浪头前陡后缓
            var d = x - Where(c); var life = Ease.Out(c.Age / (c.Lead * .7f)) * (1 - Ease.Span(c.Age, c.Lead + .12f, c.Lead + .55f)); var w = d > 0 ? 58f : 190f;
            crest = Math.Max(crest, 128 * c.Big * life * MathF.Exp(-d * d / (w * w))); // 追得紧时浪不叠高
        }
        return h + crest;
    }

    private sealed class Body(Flood f, bool front) : Fx
    {
        private readonly List<Vector2> _line = [];
        public Vector2 In(Vector2 g) => L(g);
        public override void Step(float dt) { if (front) { if (f.Step(dt)) Done = true; } else if (f._end >= 0 && f._level < .015f && f._crests.Count == 0) Done = true; }
        protected override void Paint(Ink k)
        {
            const int n = 110; float x0 = f._feet.X - 60, x1 = f._far + 170; _line.Clear();
            for (var i = 0; i <= n; i++) _line.Add(L(new Vector2(x0 + (x1 - x0) * i / n, f._feet.Y + (front ? 5 : -7))));
            float At(float u) => f.Height(x0 + (x1 - x0) * u);
            float Ends(float u) => Math.Min(1, Math.Min(u, 1 - u) * 12);
            if (!front)
            {
                k.Band(_line, At, u => 7 * Ends(u) * f._level, Pal.Ink, 4 ); k.Band(_line, At, u => 7 * Ends(u) * f._level, Pal.Blood);
                k.Band(_line, u => At(u) * .93f, u => -At(u) * (.80f + .06f * MathF.Sin(u * 70)), Pal.Rose);
                k.Band(_line, u => At(u) * .45f, u => 7 * Ends(u) * f._level, Pal.Deep);
                for (var i = 0; i < 9; i++)
                {
                    var u = Mathf.PosMod(i * .113f + f._time * .34f, 1); var h = At(u); if (h < 14) continue; var p = L(new Vector2(x0 + (x1 - x0) * u, f._feet.Y - 7 - h));
                    k.Petal(p, i + f._time * 3, 17, .7f, Pal.Ink, 2.2f); k.Petal(p, i + f._time * 3, 17, .7f, i % 3 == 0 ? Pal.Bone : Pal.Pink);
                }
                return;
            }
            // 身前只到脚踝，不挡脸也不挡血条
            float Low(float u) => Math.Min(30, At(u) * .3f);
            k.Band(_line, Low, _ => 1, Pal.Ink, 2.4f); k.Band(_line, Low, _ => 1, Pal.Blood); k.Band(_line, u => Low(u) * .9f, u => -Low(u) * .6f, Pal.Rose);
            f._drops.Paint(k);
        }
    }
}

/// <summary>一封信：掷出去，打着旋飞向敌人。</summary>
internal sealed class ThrownLetter : Fx
{
    public required Vector2 From, To;
    public required float Time;
    private Vector2 _a, _b;
    public override void Start() { _a = L(From); _b = L(To); }
    public override void Step(float dt) { if (Age > Time) Done = true; }
    protected override void Paint(Ink k)
    {
        var t = Ease.Clamp(Age / Time); var mid = (_a + _b) / 2 + new Vector2(0, -120);
        Vector2 Q(float s) => _a.Lerp(mid, s).Lerp(mid.Lerp(_b, s), s);
        List<Vector2> trail = []; var tail = Math.Max(0, t - .45f); for (var i = 0; i <= 12; i++) trail.Add(Q(tail + (t - tail) * i / 12));
        k.Band(trail, u => 9 * u, Pal.Ink, 2); k.Band(trail, u => 9 * u, Pal.Rose); k.Band(trail, u => 4 * u, Pal.Bone);
        Draw(k, Q(t), -.5f + t * 6.9f, 1, 1);
    }

    /// <summary>信封，中间一枚玫瑰火漆。<paramref name="seal"/> 是火漆的大小，0 就是已经崩掉。</summary>
    public static void Draw(Ink k, Vector2 at, float angle, float size, float seal, float open = 0)
    {
        var x = Stage.Dir(angle) * size; var y = new Vector2(-x.Y, x.X); Vector2 P(float a, float b) => at + x * a + y * b;
        ReadOnlySpan<Vector2> body = [P(-54, -36), P(54, -36), P(54, 36), P(-54, 36)], under = [P(-54, 36), P(0, -4), P(54, 36)], flap = [P(-54, -36), P(54, -36), P(0, Mathf.Lerp(8, -74, open))];
        k.Fill(body, Pal.Ink, 3.4f); k.Fill(body, Pal.Wax); k.Fill(under, Pal.Ink, 1.2f); k.Fill(under, Pal.WaxShade); k.Fill(flap, Pal.Ink, 2.2f); k.Fill(flap, Pal.Bone);
        if (seal > .02f) k.Rose(P(0, 4), 19 * size * seal, angle, Pal.Roses[0], 2.2f);
    }
}

/// <summary>遗信命中：信封弹开，火漆玫瑰涨大崩碎，信纸和花瓣飘散。寄得越多次，花瓣越多。</summary>
internal sealed class Unsealed : Fx
{
    public required Vector2 At;
    public float Power = 1;
    private readonly Petals _petals = new() { Light = (Pal.Rose, Pal.Pink, Pal.Bone), PaleEvery = 2 };
    private readonly (Vector2 P, Vector2 V, float A, float Spin, float Flip)[] _pages = new (Vector2, Vector2, float, float, float)[4];
    private Vector2 _at;
    private bool _burst;
    private const float Pop = .13f, Life = .95f;

    public override void Start()
    {
        _at = L(At);
        for (var i = 0; i < _pages.Length; i++) _pages[i] = (_at, Stage.Dir(-MathF.PI / 2 + (i - 1.5f) * .62f) * Stage.R(420, 640), Stage.R(-1, 1), Stage.R(-4, 4), Stage.R(0, 6));
    }

    public override void Step(float dt)
    {
        if (!_burst && Age > Pop) { _burst = true; _petals.Burst(_at, 26, (int)(9 * Power * Power), 820, 16, 1.3f); }
        _petals.Step(dt);
        if (_burst) for (var i = 0; i < _pages.Length; i++) { var p = _pages[i]; p.V *= MathF.Exp(-3.6f * dt); p.V.Y += 230 * dt; p.P += p.V * dt + new Vector2(MathF.Sin(Age * 6 + p.Flip) * 60 * dt, 0); p.A += p.Spin * dt; _pages[i] = p; }
        if (Age > Life && !_petals.Any) Done = true;
    }

    protected override void Paint(Ink k)
    {
        if (_burst && Age < Life)
            foreach (var (p, _, a, _, flip) in _pages)
            {
                var fade = 1 - Ease.Span(Age, Life - .3f, Life); var x = Stage.Dir(a) * 27; var turn = MathF.Cos(flip + Age * 7); var y = new Vector2(-x.Y, x.X) * 1.3f * (Math.Abs(turn) < .2f ? .2f : turn);
                ReadOnlySpan<Vector2> page = [p - x - y, p + x - y, p + x + y, p - x + y]; k.Fill(page, Pal.Ink with { A = fade }, 2.4f); k.Fill(page, (turn > 0 ? Pal.Bone : Pal.WaxShade) with { A = fade });
                if (turn > .35f) for (var i = -1; i <= 1; i++) { var c = p + y * i * .42f; k.Needle(c, x / 27, 19, 1.7f, Pal.Deep with { A = fade }); }
            }
        _petals.Paint(k);
        var t = Age / Pop; if (Age < Pop + .07f) ThrownLetter.Draw(k, _at, -.12f, 1.25f * (1 + .15f * Ease.Out(t)) * (1 - Ease.Span(Age, Pop, Pop + .07f)), 1 + 1.3f * Ease.In(t), Ease.Out(t));
    }
}

/// <summary>不速之客：敌人身后凭空立起一扇门，猛地推开，镰刀从里面劈出来，再关上不见。</summary>
internal sealed class Door : Fx
{
    /// <summary>敌人脚底（屏幕坐标）和身高。</summary>
    public required Vector2 At;
    public required float Tall, Lead;
    private Vector2 _at;
    private bool _open;
    private const float Shut = .5f, Gone = .72f;

    public override void Start() => _at = L(At) + new Vector2(58, -4);
    public override void Step(float dt) { if (!_open && Age > Lead - .05f) { _open = true; Sound.Play("door", .9f); } if (Age > Lead + Gone) Done = true; }

    protected override void Paint(Ink k)
    {
        var t = Age - Lead; var h = Math.Clamp(Tall * 1.3f, 270, 430); var w = h * .29f;
        var rise = Ease.Back(Age / Math.Max(.05f, Lead * .6f)) * (1 - Ease.In(Ease.Span(t, Shut + .08f, Gone))); if (rise < .02f) return;
        h *= rise; w *= .55f + .45f * rise; var swing = Ease.Back(Ease.Span(t, -.05f, .05f)) * (1 - Ease.In(Ease.Span(t, Shut - .1f, Shut + .04f)));
        Vector2 P(float x, float y) => _at + new Vector2(x * w, -y * h);
        Color wood = new("8a4c2b"), dark = new("5c2d1c"), leaf = new("31493d"), side = new("23352c");
        ReadOnlySpan<Vector2> frame = [P(-1.2f, 0), P(-1.2f, 1.06f), P(1.2f, 1.06f), P(1.2f, 0)], jamb = [P(1, 0), P(1, 1), P(1.2f, 1.06f), P(1.2f, 0)], hole = [P(-1, 0), P(-1, 1), P(1, 1), P(1, 0)];
        k.Fill(frame, Pal.Ink, 4.5f); k.Fill(frame, wood); k.Fill(jamb, dark); k.Fill(hole, Pal.Ink);
        // 门里透出一点暗红
        ReadOnlySpan<Vector2> glow = [P(-.8f, 0), P(-.5f, .8f), P(.5f, .8f), P(.8f, 0)]; k.Fill(glow, Pal.Deep with { A = .75f * Ease.Clamp(swing) });
        // 门扇：铰链在右边，推开后甩到右外侧
        var free = Mathf.Lerp(-1, 1.95f, swing); var tilt = .1f * MathF.Sin(Ease.Clamp(swing) * MathF.PI * .85f); var lit = swing < .5f;
        ReadOnlySpan<Vector2> panel = [P(1, 0), P(1, 1), P(free, 1 + tilt), P(free, -tilt)]; k.Fill(panel, Pal.Ink, 4); k.Fill(panel, lit ? leaf : side);
        var c = (1 + free) / 2; var half = (1 - free) / 2;
        if (Math.Abs(half) > .3f)
        {
            ReadOnlySpan<Vector2> inset = [P(c - half * .68f, .1f), P(c - half * .68f, .9f), P(c + half * .68f, .9f), P(c + half * .68f, .1f)]; k.Fill(inset, lit ? side : leaf);
            if (lit) k.Rose(P(c, .62f), h * .062f, .4f, Pal.Roses[0], 2.4f);
            k.Oval(P(c - half * .78f, .46f), 5.5f, 5.5f, Pal.Ink, 2); k.Oval(P(c - half * .78f, .46f), 5.5f, 5.5f, Pal.Gold);
        }
    }
}

/// <summary>遗信、不速之客回到手里：花瓣聚拢之后，牌上按下一枚玫瑰火漆，或者探出三朵玫瑰。</summary>
internal sealed class Return : Fx
{
    public required Func<Vector2?> To;
    public required bool Guest;
    private Vector2 _at;
    private bool _seen;
    private const float Delay = .5f, End = 1.25f;
    public override void Start() { }
    public override void Step(float dt) { if (To() is { } p) { _at = L(p); _seen = true; } if (Age > End) Done = true; }
    protected override void Paint(Ink k)
    {
        if (!_seen || Age < Delay) return;
        var t = Age - Delay; var close = 1 - Ease.In(Ease.Span(Age, End - .16f, End));
        if (Guest)
        {
            for (var i = 0; i < 3; i++) { var s = Ease.Back((t - i * .07f) / .18f) * close; if (s > .03f) k.Rose(_at + new Vector2((i - 1) * 78, i == 1 ? -152 : -128), (i == 1 ? 34 : 25) * s, i * 2 + 1.8f * Ease.Out(t / .4f), Pal.Roses[i], 2.8f); }
            return;
        }
        // 火漆从大到小按下去，压出一圈
        var press = Ease.In(t / .11f); var r = Mathf.Lerp(84, 37, press) * close; var a = Ease.Clamp(t / .05f); var p = _at + new Vector2(0, -10);
        var ring = Ease.Span(t, .11f, .4f); if (ring is > 0 and < 1) { _line.Clear(); for (var i = 0; i <= 40; i++) _line.Add(p + Stage.Dir(MathF.Tau * i / 40) * (44 + 64 * Ease.Out(ring))); k.Band(_line, _ => 5 * (1 - ring), Pal.Ink, 1.6f); k.Band(_line, _ => 5 * (1 - ring), Pal.Rose); }
        if (a < .5f || r < 3) return;
        for (var i = 0; i < 7; i++) k.Oval(p + Stage.Dir(i * .9f) * r * .86f, r * (.42f + .05f * (i % 3)), r * .42f, Pal.Ink, 3);
        for (var i = 0; i < 7; i++) k.Oval(p + Stage.Dir(i * .9f) * r * .86f, r * (.42f + .05f * (i % 3)), r * .42f, Pal.Deep);
        k.Oval(p, r, r, Pal.Deep); k.Rose(p, r * .86f, .5f, Pal.Roses[0], 2.8f);
    }
    private readonly List<Vector2> _line = [];
}
