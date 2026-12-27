namespace EntelechiaFX;

/// <summary>牌被消耗：化成一把花瓣，从烧掉的地方散开。声音用游戏自己的。</summary>
internal sealed class Scatter : Fx
{
    public required Vector2 At;
    private readonly Petals _petals = new() { Light = (Pal.Rose, Pal.Pink, Pal.Bone), PaleEvery = 3 };
    private Vector2 _at;
    private int _left = N;
    private const int N = 16;
    public override void Start() => _at = L(At);
    public override void Step(float dt)
    {
        // 跟着牌从下往上烧，一片一片剥落
        while (_left > 0 && Age > (N - _left) * .024f) { _petals.Burst(_at + new Vector2(Stage.R(-105, 105), 150 - 300 * (N - _left) / (float)N), 10, 1, 520, 23, 1.4f, -MathF.PI / 2, .9f); _left--; }
        _petals.Step(dt); if (_left == 0 && !_petals.Any) Done = true;
    }
    protected override void Paint(Ink k) => _petals.Paint(k);
}

/// <summary>牌从消耗牌堆回来：花瓣倒着聚回牌上。</summary>
internal sealed class Regather : Fx
{
    public required Vector2 From;
    /// <summary>牌现在在哪（屏幕坐标），牌还在飞就一直跟着。</summary>
    public required Func<Vector2?> To;
    private readonly (float Delay, float Bow, float Size, float Turn, bool Pale)[] _p = new (float, float, float, float, bool)[14];
    private Vector2 _a, _b;
    private const float Time = .5f;

    public override void Start()
    {
        _a = _b = L(From);
        for (var i = 0; i < _p.Length; i++) _p[i] = (i * .022f, Stage.R(-190, 190), Stage.R(15, 23), Stage.R(0, 6), i % 3 == 0);
    }

    public override void Step(float dt)
    {
        if (To() is { } to) _b = L(to);
        if (Age > Time + _p.Length * .022f || _b == _a && Age > .1f) Done = true;
    }

    protected override void Paint(Ink k)
    {
        if (_b == _a) return;
        var n = (_b - _a).Normalized(); n = new(-n.Y, n.X);
        foreach (var (delay, bow, size, turn, pale) in _p)
        {
            var t = (Age - delay) / Time; if (t is <= 0 or >= 1) continue;
            var s = Ease.InOut(t); var p = _a.Lerp(_b, s) + n * bow * MathF.Sin(s * MathF.PI); var flip = MathF.Cos(turn + t * 9); var r = size * Math.Min(1, t * 6) * Math.Min(1, (1 - t) * 5);
            k.Petal(p, turn + t * 7, r, flip, Pal.Ink, 1.8f); k.Petal(p, turn + t * 7, r, flip, pale ? Pal.Pink : flip < 0 ? Pal.Deep : Pal.Blood);
        }
    }
}

/// <summary>玫瑰盛开之处：敌人脚边绽开一丛玫瑰，随即散成花瓣。</summary>
internal sealed class Bloom : Fx
{
    /// <summary>脚底（屏幕坐标）和敌人的宽。</summary>
    public required Vector2 At;
    public float Width = 200;
    public int Tint;
    private readonly Petals _petals = new() { Light = (Pal.Rose, Pal.Pink, Pal.Bone), PaleEvery = 2 };
    private (Vector2 P, float R, float Delay, float Turn, int Tint)[] _r = [];
    private bool _gone;
    private const float Hold = .34f;

    public override void Start()
    {
        var at = L(At); var w = Math.Clamp(Width * .3f, 48, 105);
        _r = [(at + new Vector2(-w * 1.02f, -30), 27, .05f, Stage.R(0, 6), Tint + 1), (at + new Vector2(w * 1.05f, -28), 25, .08f, Stage.R(0, 6), Tint + 2), (at + new Vector2(0, -52), 45, 0, Stage.R(0, 6), Tint)];
    }

    public override void Step(float dt)
    {
        if (!_gone && Age > Hold) { _gone = true; foreach (var r in _r) _petals.Burst(r.P, r.R * .6f, r.R > 30 ? 7 : 3, 520, 13, 1.1f, -MathF.PI / 2, 1.7f); }
        _petals.Step(dt); if (_gone && !_petals.Any) Done = true;
    }

    protected override void Paint(Ink k)
    {
        foreach (var (p, r, delay, turn, tint) in _r)
        {
            var t = Age - delay; if (t <= 0 || Age > Hold + .07f) continue;
            // 旋开，散的一瞬先涨一圈
            var s = Ease.Back(t / .2f) * (1 + .25f * Ease.Span(Age, Hold - .04f, Hold + .04f)); if (Age > Hold + .03f) s *= .5f;
            k.Rose(p, r * s, turn + 2.2f * Ease.Out(t / .3f), Pal.Roses[tint % 3], 3);
        }
        _petals.Paint(k);
    }
}

/// <summary>斩断因缘被消耗：她和每个敌人之间绷着一根红线，一刀全断。</summary>
internal sealed class Sever : Fx
{
    public required Vector2 From;
    public required List<Vector2> To;
    private readonly List<Vector2> _line = [], _to = [];
    private readonly Drops _drops = new();
    private Vector2 _a, _cut;
    private float _floor;
    private bool _done;
    public required float Floor;
    private const float Snap = .05f;

    public override void Start()
    {
        _a = L(From); _to.AddRange(To.Select(L)); _floor = L(new Vector2(From.X, Floor)).Y;
        _cut = _a + new Vector2((_to.Min(t => t.X) - _a.X) * .5f, -10);
        Sound.Play("slash");
    }

    public override void Step(float dt)
    {
        if (!_done && Age > Snap) { _done = true; foreach (var t in _to) _drops.Spray(Mid(t), -MathF.PI / 2, 1.5f, 4, 460, 7, _floor); }
        _drops.Step(dt); if (Age > .75f && !_drops.Any) Done = true;
    }

    private Vector2 Mid(Vector2 t) => _a.Lerp(t, (_cut.X - _a.X) / (t.X - _a.X));

    protected override void Paint(Ink k)
    {
        var fall = Math.Max(0, Age - Snap); var back = Ease.Out(fall / .3f); var thin = 1 - Ease.Span(fall, .3f, .6f);
        if (thin > 0)
            foreach (var t in _to)
                foreach (var end in (Vector2[])[_a, t])
                {
                    // 断开的两截各自弹回去、垂下来
                    var m = Mid(t); var tip = end.Lerp(m, 1 - .55f * back) + new Vector2(MathF.Sin(fall * 22) * 16 * (1 - back), 150 * Ease.In(fall / .5f) + 30 * back); _line.Clear();
                    for (var i = 0; i <= 16; i++) { var u = i / 16f; _line.Add(end.Lerp(tip, u) + new Vector2(0, MathF.Sin(u * MathF.PI) * (12 + 95 * back) + MathF.Sin(u * 15 - fall * 34) * 9 * u * (fall > 0 ? 1 - back : 0))); }
                    k.Band(_line, _ => 5.5f * thin, Pal.Ink, 2.8f * thin); k.Band(_line, _ => 5.5f * thin, Pal.Blood); k.Band(_line, _ => 3.6f * thin, _ => -.6f * thin, Pal.Rose);
                }
        _drops.Paint(k);
        if (Age < Snap * .4f || Age > .42f) return;
        var g = Age - Snap * .4f; var open = Ease.Out(g / .06f); var close = 1 - Ease.Span(g, .12f, .38f); var dir = Stage.Dir(-1.22f);
        k.Needle(_cut, dir, 640 * open, 19 * close, Pal.Ink, 6 * close); k.Needle(_cut, dir, 640 * open, 19 * close, Pal.Bone); k.Needle(_cut, dir, 600 * open, 7 * close, Pal.Rose);
        var star = Ease.Back(g / .12f) * close; var sp = _cut + dir * 235;
        k.Star(sp, 62 * star, g * 1.2f, Pal.Ink, 4 * star); k.Star(sp, 62 * star, g * 1.2f, Pal.Gold); k.Star(sp, 26 * star, g * 1.2f, Pal.Cream);
    }
}
