namespace EntelechiaFX;

/// <summary>她就是血河：脚下一汪流动的血，剩的回合越少越小；失去的生命落进来，溅起一圈。</summary>
/// <remarks>由 <see cref="Aura"/> 持有，坐标都在它的后层里。</remarks>
internal sealed class River
{
    private float _size, _time, _splash = 9, _wait;
    private int _turns;
    private Vector2 _at;
    private readonly List<float> _rings = [];
    private readonly Vector2[] _edge = new Vector2[44];
    private readonly List<Vector2> _line = [];
    public bool Any => _size > .01f;

    /// <summary>又欠下一笔。</summary>
    public void Splash() { _splash = 0; _rings.Add(0); }

    /// <returns>刚刚开始流淌。</returns>
    public bool Step(float dt, Vector2 feet, int turns)
    {
        var began = turns > 0 && _turns == 0; if (began) _wait = .75f; // 等大潮退下去，这一汪才留在脚边
        if (turns != _turns && turns > 0 && !began) _rings.Add(0);
        _turns = turns; _time += dt; _splash += dt; _at = feet + new Vector2(0, -4); _wait -= dt;
        var goal = turns <= 0 || _wait > 0 ? 0 : Math.Min(1, .58f + .14f * turns);
        _size += (goal - _size) * (1 - MathF.Exp(-(goal == 0 ? 7 : 5) * dt));
        for (var i = _rings.Count - 1; i >= 0; i--) if ((_rings[i] += dt) > .7f) _rings.RemoveAt(i);
        return began;
    }

    private Vector2 P(float a, float r) => new Vector2(MathF.Cos(a) * 262, MathF.Sin(a) * 40) * r * _size;

    private void Edge(float shrink, Vector2 move)
    {
        for (var i = 0; i < _edge.Length; i++)
        {
            var a = MathF.Tau * i / _edge.Length;
            _edge[i] = _at + move + P(a, shrink * (1 + .045f * MathF.Sin(a * 3 + _time * 1.5f) + .028f * MathF.Sin(a * 5 - _time * 2.3f)));
        }
    }

    public void PaintBack(Ink k)
    {
        if (!Any) return;
        Edge(1, default); k.Fill(_edge, Pal.Ink, 3.4f); k.Fill(_edge, Pal.Deep);
        // 靠下露出一截暗红，压在上面的血条才看得清
        Edge(.88f, new(0, -11 * _size)); k.Fill(_edge, Pal.Blood);
        // 绕着她流的水纹
        for (var i = 0; i < 7; i++)
        {
            var r = .42f + .075f * i; var a = _time * (.9f - .07f * i) + i * 2.4f; _line.Clear();
            for (var j = 0; j <= 9; j++) _line.Add(_at + new Vector2(0, -11) + P(a + j * .055f, r));
            k.Band(_line, u => 2.5f * _size * MathF.Sin(u * MathF.PI), i % 3 == 0 ? Pal.Pink : Pal.Rose);
        }
        foreach (var t in _rings)
        {
            _line.Clear(); var r = .2f + .75f * Ease.Out(t / .7f); for (var j = 0; j <= 40; j++) _line.Add(_at + new Vector2(0, -4) + P(MathF.Tau * j / 40, r));
            k.Band(_line, _ => 3.2f * (1 - t / .7f), Pal.Bone);
        }
        for (var i = 0; i < 4; i++)
        {
            var a = _time * .42f + i * 1.75f; var p = _at + new Vector2(0, -6 + MathF.Sin(_time * 2 + i) * 1.5f) + P(a, .62f + .09f * i);
            k.Petal(p, a * 1.6f + i, 10.5f * _size, .62f, Pal.Ink, 1.8f); k.Petal(p, a * 1.6f + i, 10.5f * _size, .62f, i % 2 == 0 ? Pal.Pink : Pal.Rose);
        }
    }

    /// <summary>没过脚踝的那道浪，和溅起来的血。</summary>
    public void PaintFront(Ink k, Transform2D tf)
    {
        if (!Any) return;
        var at = tf * _at; _line.Clear(); var w = 118 * _size;
        for (var i = 0; i <= 24; i++) { var u = i / 12f - 1; _line.Add(at + new Vector2(u * w, -1)); }
        float Top(float u) { var e = MathF.Sin(u * MathF.PI); return _size * MathF.Sqrt(e) * (11 + 4.5f * MathF.Sin(u * 13 + _time * 3.1f)); }
        float Low(float u) => 5 * _size * MathF.Sqrt(MathF.Sin(u * MathF.PI));
        if (_splash < .42f)
            for (var pass = 0; pass < 3; pass++)
                for (var i = 0; i < 7; i++)
                {
                    var u = i / 3f - 1; var t = _splash - Math.Abs(u) * .04f; if (t <= 0) continue;
                    var h = (104 - 52 * Math.Abs(u) + 16 * (i % 2)) * Ease.Out(t / .1f) * (1 - Ease.In(Ease.Span(t, .1f, .38f))); if (h < 3) continue;
                    var up = new Vector2(u * .55f, -1).Normalized(); var foot = at + new Vector2(u * w * .86f, 2);
                    if (pass == 0) k.Tongue(foot, up, h, 13, u * 16, Pal.Ink, 2.8f); else if (pass == 1) k.Tongue(foot, up, h, 13, u * 16, Pal.Blood); else k.Tongue(foot, up, h * .6f, 5, u * 8, Pal.Rose);
                }
        k.Band(_line, Top, Low, Pal.Ink, 2.6f); k.Band(_line, Top, Low, Pal.Blood); k.Band(_line, u => Top(u) * .72f, u => -Top(u) * .42f, Pal.Rose);
    }
}

/// <summary>她就是血河打出时：身后升起一轮淡月，血潮从地平线漫上来，又退回她脚边。</summary>
internal sealed class Tide : Fx
{
    public required Vector2 Feet;
    private Vector2 _at;
    private readonly List<Vector2> _line = [];
    private const float Up = .42f, Fall = .95f, End = 1.55f, High = -135;
    private float _out; // 整道浪都沉到屏幕下沿以外的高度

    public override void Start()
    {
        _at = L(Feet);
        var screen = Node.GetViewportTransform().AffineInverse() * new Vector2(0, Node.GetViewportRect().Size.Y);
        _out = Math.Max(150, L(screen).Y - _at.Y + 45);
    }
    public override void Step(float dt) { if (Age > End) Done = true; }

    private float Level => Age < Fall ? Mathf.Lerp(_out, High, Ease.Out(Age / Up)) : Mathf.Lerp(High, _out, Ease.InOut(Ease.Span(Age, Fall, End)));
    private float Wave(float x, int i) => i == 0 ? MathF.Sin(x * .0062f + Age * 2.6f) * 19 + MathF.Sin(x * .0141f - Age * 3.4f) * 7 : MathF.Sin(x * .0055f - Age * 3 + 2) * 17 + MathF.Sin(x * .012f + Age * 2) * 6;

    protected override void Paint(Ink k)
    {
        var fade = 1 - Ease.Span(Age, Fall, End - .05f); var rise = Ease.Out(Age / .6f);
        // 夜色压下来，只剩月亮和河
        ReadOnlySpan<Vector2> sky = [_at + new Vector2(-4000, -3000), _at + new Vector2(4000, -3000), _at + new Vector2(4000, 3000), _at + new Vector2(-4000, 3000)];
        k.Fill(sky, new Color("3a0a1e") with { A = .8f * Ease.Out(Age / .2f) * fade });
        var moon = _at + new Vector2(0, -150 - 150 * rise);
        k.Oval(moon, 176, 176, Pal.Ink with { A = fade }, 4); k.Oval(moon, 176, 176, new Color("e9a58c") with { A = fade }); k.Oval(moon + new Vector2(-9, -9), 160, 160, Pal.Moon with { A = fade });
        for (var i = 0; i < 2; i++)
        {
            _line.Clear(); for (var x = -2400; x <= 2400; x += 60) _line.Add(_at + new Vector2(x, Level + i * 74 + Wave(x, i)));
            k.Band(_line, _ => 0, _ => 1500, Pal.Ink, 4.5f); k.Band(_line, _ => 0, _ => 1500, i == 0 ? Pal.Blood : Pal.Deep);
            for (var j = 0; j < 14; j++)
            {
                // 浪面上一弯一弯的反光
                var cx = -1300 + j * 195 + i * 90 + Age * (i == 0 ? 90 : -70); _line.Clear();
                for (var q = 0; q <= 8; q++) { var x = cx + q * 11; _line.Add(_at + new Vector2(x, Level + i * 74 + Wave(x, i) + 32 + j % 3 * 8 - MathF.Sin(q / 8f * MathF.PI) * 7)); }
                k.Band(_line, u => 3.6f * MathF.Sin(u * MathF.PI), i == 0 ? Pal.Rose : Pal.Blood);
            }
            for (var j = 0; j < 9; j++)
            {
                var x = -1050 + j * 263 + i * 130 + Age * (i == 0 ? 130 : -100); var p = _at + new Vector2(x, Level + i * 74 + Wave(x, i) + 6);
                k.Petal(p, j * 1.3f + Age, 19, .7f, Pal.Ink, 2.4f); k.Petal(p, j * 1.3f + Age, 19, .7f, j % 3 == 0 ? Pal.Bone : Pal.Pink);
            }
        }
    }
}

/// <summary>血河到期：欠下的一次还清，血从脚下倒刺上来。高的在她身后，身前只有矮的一排，不挡脸。</summary>
internal sealed class Payback : Fx
{
    public required Vector2 Feet, Chest;
    public required int Debt;
    public required bool Front;
    private readonly Drops _drops = new();
    private (float X, float H, float W, float Lean, float Delay)[] _s = [];
    private Vector2 _at;
    private float _force;

    public override void Start()
    {
        _at = L(Feet); _force = Math.Clamp(.75f + Debt / 45f, .8f, 1.4f); var n = Front ? 6 : 9; _s = new (float, float, float, float, float)[n];
        for (var i = 0; i < n; i++)
        {
            var u = i / (n - 1f) * 2 - 1;
            _s[i] = (u * (Front ? 150 : 205) + Stage.R(-12, 12), (Front ? 66 : 330 - 170 * Math.Abs(u)) * Stage.R(.75f, 1.12f) * _force, (Front ? 13 : 25) * Stage.R(.85f, 1.15f), u * (Front ? .5f : .34f), Math.Abs(u) * .05f + Stage.R(0, .02f));
        }
        if (!Front) return;
        _drops.Spray(L(Chest), -MathF.PI / 2, 1.5f, (int)(18 * _force), 950, 10, _at.Y);
        Sound.Play("debt");
    }

    public override void Step(float dt) { _drops.Step(dt); if (Age > .7f && !_drops.Any) Done = true; }

    protected override void Paint(Ink k)
    {
        var pool = Ease.Out(Age / .08f) * (1 - Ease.In(Ease.Span(Age, .3f, .66f)));
        if (!Front && pool > .02f) { k.Oval(_at, 250 * pool, 30 * pool, Pal.Ink, 3.4f); k.Oval(_at, 250 * pool, 30 * pool, Pal.Deep); }
        for (var pass = 0; pass < 4; pass++)
            foreach (var (x, h0, w, lean, delay) in _s)
            {
                var t = Age - delay; if (t is <= 0 or > .6f) continue;
                var h = h0 * Ease.Back(t / .12f) * (1 - Ease.In(Ease.Span(t, .2f, .56f))); if (h < 4) continue;
                var foot = _at + new Vector2(x, Front ? 5 : 8); var up = new Vector2(lean, -1).Normalized(); var bend = lean * h * .35f;
                switch (pass) { case 0: k.Tongue(foot, up, h, w, bend, Pal.Ink, 3.4f); break; case 1: k.Tongue(foot, up, h, w, bend, Pal.Deep); break; case 2: k.Tongue(foot, up, h * .86f, w * .7f, bend * .8f, Pal.Blood); break; default: k.Tongue(foot, up, h * .5f, w * .3f, bend * .4f, Pal.Rose); break; }
            }
        // 盖住根部，像从一汪血里长出来
        if (!Front && pool > .02f) k.Oval(_at + new Vector2(0, 8), 236 * pool, 19 * pool, Pal.Blood);
        _drops.Paint(k);
    }
}
