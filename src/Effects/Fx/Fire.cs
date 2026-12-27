namespace EntelechiaFX;

/// <summary>火从敌人脚下裹上来：后排高、前排矮，各烧各的，撕成几缕再熄。</summary>
internal sealed class Fire : Fx
{
    /// <summary>脚底位置（屏幕坐标）；<see cref="Width"/>、<see cref="Tall"/> 是敌人的宽和高。</summary>
    public required Vector2 At;
    public float Width = 220, Tall = 200, Size = 1, Delay;
    private struct Lick { public Vector2 P; public float Delay, Life, H, W, Phase, Drift; }
    private Lick[] _t = [];
    private readonly (Vector2 P, Vector2 V, float R, float Life)[] _s = new (Vector2, Vector2, float, float)[11];
    private Sprite2D? _glow;

    public override void Start()
    {
        var at = L(At); var half = Math.Clamp(Width * .5f, 70, 190) * MathF.Sqrt(Size); var tall = Math.Clamp(Tall * .85f, 120, 260) * Size;
        var n = 7 + (int)(half / 20); _t = new Lick[n];
        for (var i = 0; i < n; i++)
        {
            // 后半截下标是前排；横向打散，高矮不齐
            var front = i >= n * 3 / 5; var row = front ? n - n * 3 / 5 : n * 3 / 5; var u = (front ? i - n * 3 / 5 : i) / Math.Max(1f, row - 1) * 2 - 1;
            var h = tall * (front ? .5f : 1) * (1 - .4f * u * u) * Stage.R(.6f, 1.15f);
            _t[i] = new Lick { P = at + new Vector2(u * half * (front ? .72f : .84f) + Stage.R(-9, 9), front ? 8 : -6), Delay = Delay + Math.Abs(u) * .05f + Stage.R(0, .07f) + (front ? .03f : 0), Life = Stage.R(.36f, .56f), H = h, W = h * Stage.R(.15f, .21f) + half * .13f, Phase = Stage.R(0, 6), Drift = Stage.R(-26, 26) + u * 14 };
        }
        for (var i = 0; i < _s.Length; i++) _s[i] = (at + new Vector2(Stage.R(-half, half), Stage.R(-tall * .5f, 0)), new Vector2(Stage.R(-90, 90), Stage.R(-460, -190)) * Size, Stage.R(2, 5) * Size, Delay + Stage.R(.35f, .75f));
        _glow = Glow(at + new Vector2(0, -tall * .35f), half * 4.2f, Pal.Flame with { A = 0 });
    }

    public override void Step(float dt)
    {
        var t = Age - Delay;
        if (t < 0) return;
        for (var i = 0; i < _s.Length; i++) { _s[i].P += _s[i].V * dt; _s[i].V *= MathF.Exp(-2.2f * dt); _s[i].V.X += MathF.Sin(Age * 14 + i * 2) * 500 * dt; }
        _glow!.Modulate = Pal.Flame with { A = .5f * Ease.Span(t, 0, .05f) * (1 - Ease.Span(t, .08f, .55f)) };
        if (t > .8f) Done = true;
    }

    protected override void Paint(Ink k)
    {
        for (var layer = 0; layer < 4; layer++)
            foreach (var f in _t)
            {
                var t = (Age - f.Delay) / f.Life;
                if (t is <= 0 or >= 1) continue;
                var grow = Ease.Out(t / .3f); var die = Ease.In(Ease.Span(t, .3f, 1));
                // 熄的时候脚下先断，火苗脱开往上飘
                k.Flame(f.P + new Vector2(f.Drift * t, -f.H * .7f * die), f.H * grow * (1 - .7f * die), f.W * (.5f + .5f * grow) * (1 - die), f.Phase + Age * 15, 3 * (1 - die), layer);
            }
        if (Age < Delay) return;
        for (var i = 0; i < _s.Length; i++)
        {
            var (p, _, r, life) = _s[i]; var a = 1 - Age / life;
            if (a > 0) k.Oval(p, r * a + .6f, r * a * 1.3f + .6f, i % 3 == 0 ? Pal.Cream : Pal.Gold);
        }
    }
}

/// <summary>燃烧：一点烛火从蜡烛上跳起来，悬一下，知道烧谁之后直扑过去。</summary>
internal sealed class Ember : Fx
{
    public required Vector2 From;
    private Vector2 _p, _v, _a;
    private float _go = -1;
    private readonly List<Vector2> _to = [];
    private readonly List<Vector2> _trail = [];
    private const float Dash = .09f;

    public override void Start() { _p = L(From); _v = new Vector2(Stage.R(-60, 60), -430); }

    /// <summary>目标定了（屏幕坐标），长明时会有好几个。</summary>
    public void Aim(IEnumerable<Vector2> targets) { _to.AddRange(targets.Select(L)); _a = _p; _go = Age; }

    public override void Step(float dt)
    {
        if (_go < 0)
        {
            _v *= MathF.Exp(-7 * dt); _p += _v * dt;
            if (Age > 1.2f) Done = true;
        }
        else if (Age - _go > Dash + .12f) Done = true;
    }

    protected override void Paint(Ink k)
    {
        if (_go < 0)
        {
            var s = Ease.Back(Age / .14f) * (1 - Ease.Span(Age, .95f, 1.2f));
            k.Flame(_p + new Vector2(0, 12 * s), 40 * s, 12 * s, Age * 19);
            return;
        }
        var t = Age - _go; var head = Ease.Clamp(t / Dash); var tail = Ease.Span(t, .03f, Dash + .12f);
        foreach (var b in _to)
        {
            _trail.Clear(); var mid = (_a + b) / 2 + new Vector2(0, -70);
            for (var i = 0; i <= 14; i++) { var s = tail + (head - tail) * i / 14; _trail.Add(_a.Lerp(mid, s).Lerp(mid.Lerp(b, s), s)); }
            if (head - tail < .02f) continue;
            float Half(float u) => 11 * u * Math.Min(1, (1 - u) * 6 + .3f);
            k.Band(_trail, Half, Pal.Deep, 2.4f); k.Band(_trail, Half, Pal.Flame); k.Band(_trail, u => Half(u) * .6f, Pal.Gold); k.Band(_trail, u => Half(u) * .28f, Pal.Cream);
        }
    }
}
