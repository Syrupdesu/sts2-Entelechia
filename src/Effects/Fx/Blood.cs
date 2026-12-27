namespace EntelechiaFX;

/// <summary>流血：胸口划开一道细口，血珠先被甩开，再慢下来——它们随后由 <see cref="Aura"/> 接住，悬在身边。</summary>
internal sealed class Bleed : Fx
{
    public required Vector2 Chest;
    public required float Floor;
    public required int Amount;
    private readonly Drops _drops = new();
    private Vector2 _at;

    public override void Start()
    {
        _at = L(Chest);
        _drops.Spray(_at, -MathF.PI / 2, 1.3f, 3 + Math.Min(8, Amount), 520, 7, L(new Vector2(Chest.X, Floor)).Y);
    }

    public override void Step(float dt) { _drops.Step(dt); if (Age > .3f && !_drops.Any) Done = true; }

    protected override void Paint(Ink k)
    {
        _drops.Paint(k);
        if (Age > .26f) return;
        var close = 1 - Ease.Span(Age, .08f, .26f); var dir = Stage.Dir(-.62f); var half = 62 * (.3f + .7f * Ease.Out(Age / .07f));
        k.Needle(_at, dir, half, 7 * close, Pal.Ink, 3 * close);
        k.Needle(_at, dir, half, 7 * close, Pal.Rose);
        k.Needle(_at, dir, half * .8f, 3 * close, Pal.Bone);
    }
}

/// <summary>收血：几缕血线从伤口抽出来，绕个弯钻回她胸口。</summary>
internal sealed class Siphon : Fx
{
    public required Vector2 From;
    public required Vector2 To;
    public required int Amount;

    private sealed class Thread { public Vector2 A, B, C, D; public float Delay, Time, Width, Phase; public bool Home; }
    private readonly List<Thread> _all = [];
    private readonly List<Vector2> _line = [];
    private readonly Petals _petals = new();
    private Vector2 _to;
    private float _hit = -1;

    public override void Start()
    {
        var a = L(From); _to = L(To); var n = Math.Clamp(1 + Amount / 2, 1, 6); var span = _to - a;
        for (var i = 0; i < n; i++)
        {
            // 上下交替着绕，越往外的弯得越大
            var side = (i % 2 == 0 ? -1 : 1) * (70 + 46 * i) * Stage.R(.8f, 1.2f);
            _all.Add(new Thread
            {
                A = a + new Vector2(Stage.R(-18, 18), Stage.R(-24, 24)), B = a - span * .10f + new Vector2(0, side), C = a + span * .55f + new Vector2(0, side * 1.1f), D = _to,
                Delay = i * .035f, Time = Stage.R(.30f, .36f), Width = Stage.R(4.5f, 7) * (n == 1 ? 1.15f : 1), Phase = Stage.R(0, 6),
            });
        }
    }

    public override void Step(float dt)
    {
        _petals.Step(dt);
        var left = false;
        foreach (var t in _all)
        {
            var age = Age - t.Delay;
            if (!t.Home && age >= t.Time)
            {
                t.Home = true;
                if (_hit < 0) { _hit = Age; _petals.Burst(_to, 16, 2 + Math.Min(5, Amount), 260, 11, .9f); Sound.Play("siphon_in"); }
            }
            left |= age < t.Time + .2f;
        }
        if (!left && Age - _hit > .4f && !_petals.Any) Done = true;
    }

    protected override void Paint(Ink k)
    {
        for (var pass = 0; pass < 3; pass++)
            foreach (var t in _all)
            {
                var age = Age - t.Delay;
                if (age <= 0 || age > t.Time + .2f) continue;
                var head = Ease.InOut(age / t.Time); var tail = Ease.InOut(Ease.Span(age, t.Time * .38f, t.Time + .2f));
                if (head - tail < .01f) continue;
                _line.Clear();
                const int n = 26;
                for (var i = 0; i <= n; i++)
                {
                    var s = tail + (head - tail) * i / n; var q = 1 - s;
                    var p = t.A * (q * q * q) + t.B * (3 * q * q * s) + t.C * (3 * q * s * s) + t.D * (s * s * s);
                    _line.Add(p + new Vector2(0, MathF.Sin(s * 13 + t.Phase - Age * 16) * 7 * MathF.Sin(MathF.PI * s)));
                }
                // 头粗尾细，中间有几颗鼓起的血珠往前跑
                float Half(float u) => t.Width * (.18f + .82f * MathF.Pow(u, 1.3f)) * Math.Min(1, (1 - u) * 14 + .25f) * (1 + .5f * MathF.Max(0, MathF.Sin(u * 15 + t.Phase - Age * 26)));
                if (pass == 0) k.Band(_line, Half, Pal.Ink, 2.4f);
                else if (pass == 1) k.Band(_line, Half, Pal.Blood);
                else k.Band(_line, u => Half(u) * .62f, u => -Half(u) * .12f, Pal.Rose);
            }
        _petals.Paint(k);
        if (_hit < 0) return;
        // 回到身上：胸口一圈收紧的玫红
        var h = (Age - _hit) / .3f;
        if (h > 1) return;
        var r = 58 * (1 - Ease.Out(h)) + 10; var w = 7 * (1 - h);
        _line.Clear();
        for (var i = 0; i <= 32; i++) _line.Add(_to + Stage.Dir(MathF.Tau * i / 32) * r);
        k.Band(_line, _ => w, Pal.Ink, 2 * (1 - h)); k.Band(_line, _ => w, Pal.Rose); k.Band(_line, _ => w * .35f, Pal.Bone);
    }
}
