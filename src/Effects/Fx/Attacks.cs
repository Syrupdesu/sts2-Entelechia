namespace EntelechiaFX;

/// <summary>萃取：一条血舌甩出去，卷住敌人，拽回来。</summary>
internal sealed class Lash : Fx
{
    public required Vector2 From, To;
    public required float Lead;
    private Vector2 _a, _b;
    private readonly List<Vector2> _line = [];
    private const float Back = .26f;
    public override void Start() { _a = L(From); _b = L(To); }
    public override void Step(float dt) { if (Age > Lead + Back) Done = true; }
    protected override void Paint(Ink k)
    {
        var reach = Age < Lead ? Ease.Out(Age / Lead) : 1 - Ease.In((Age - Lead - .05f) / (Back - .05f)); if (reach < .04f) return;
        var tip = _a.Lerp(_b, reach); var d = tip - _a; var n = new Vector2(-d.Y, d.X).Normalized(); var curl = Ease.Span(Age, Lead * .7f, Lead); _line.Clear();
        for (var i = 0; i <= 34; i++) { var u = i / 34f; _line.Add(_a + d * u + n * (MathF.Sin(u * MathF.PI) * -92 * (1.1f - reach * .6f) + MathF.Sin(u * 11 - Age * 40) * 15 * MathF.Sin(u * MathF.PI))); }
        for (var i = 1; i <= 12; i++) _line.Add(tip + (Stage.Dir(MathF.PI * .5f - i * .42f) - Vector2.Down) * new Vector2(34, 34) * curl * (1 - i * .03f));
        float Half(float u) => 13 * MathF.Min(1, u * 6 + .5f) * (1 - .55f * u) * MathF.Min(1, (1 - u) * 14 + .2f);
        k.Band(_line, Half, Pal.Ink, 3.4f); k.Band(_line, Half, Pal.Blood); k.Band(_line, u => Half(u) * .62f, u => -Half(u) * .1f, Pal.Rose);
    }
}

/// <summary>血线：几根绷紧的红线交错穿过敌人，停一瞬，一起崩断。</summary>
internal sealed class Threads : Fx
{
    public required Vector2 At;
    public required float Floor, Lead;
    private Vector2 _at; private float _floor; private bool _snap;
    private readonly (float Angle, float Off, float Delay)[] _t = new (float, float, float)[6];
    private readonly Drops _drops = new();
    private const float Hold = .16f, Gone = .42f;
    public override void Start() { _at = L(At); _floor = L(new Vector2(At.X, Floor)).Y; for (var i = 0; i < _t.Length; i++) _t[i] = (i * MathF.PI / 6 + Stage.R(-.12f, .12f) + .2f, Stage.R(-26, 26), i * Lead / 8); }
    public override void Step(float dt) { if (!_snap && Age > Lead + Hold) { _snap = true; foreach (var (a, o, _) in _t) _drops.Spray(_at + Stage.Dir(a + MathF.PI / 2) * o, a, 3, 2, 480, 7, _floor); } _drops.Step(dt); if (Age > Lead + Gone && !_drops.Any) Done = true; }
    protected override void Paint(Ink k)
    {
        for (var pass = 0; pass < 3; pass++)
            foreach (var (a, off, delay) in _t)
            {
                var d = Stage.Dir(a); var n = new Vector2(-d.Y, d.X); var run = Ease.Out((Age - delay) / .07f); if (Age < delay) continue; var broke = Ease.Out(Ease.Span(Age, Lead + Hold, Lead + Gone)); var c = _at + n * off; const float far = 330;
                foreach (var side in (float[])[-1, 1])
                {
                    if (run < 1 && side > 0) continue; // 还在穿过去：只有一根
                    var from = c + d * side * far; var to = run < 1 ? from.Lerp(c + d * far, run) : c + d * side * far * .96f * broke; // 断了就往两头缩
                    var w = 3.6f * (1 - broke); if (w < .4f) continue; Vector2[] line = [from, to]; k.Band(line, _ => w, pass == 0 ? Pal.Ink : pass == 1 ? Pal.Blood : Pal.Rose, pass == 0 ? 2.4f : pass == 1 ? 0 : -w * .55f);
                }
            }
        var s = Ease.Back(Ease.Span(Age, Lead * .8f, Lead + .06f)) * (1 - Ease.Span(Age, Lead + Hold, Lead + Hold + .08f)); if (s > .03f) { k.Star(_at, 46 * s, .3f, Pal.Ink, 3); k.Star(_at, 46 * s, .3f, Pal.Bone); }
        _drops.Paint(k);
    }
}

/// <summary>滴血不漏：溅出去的血停在半空，然后一滴不剩地飞进她手边的杯子里。</summary>
internal sealed class Suspend : Fx
{
    public required Vector2 At, To;
    public int Count = 14;
    private (Vector2 P, float R, float Delay)[] _d = [];
    private Vector2 _a, _b;
    private readonly List<Vector2> _line = [];
    private const float Hang = .22f, Fly = .26f;
    public override void Start() { _a = L(At); _b = L(To); _d = new (Vector2, float, float)[Count]; for (var i = 0; i < Count; i++) _d[i] = (Stage.Dir(MathF.Tau * i / Count + Stage.R(-.2f, .2f)) * Stage.R(70, 165), Stage.R(6, 12), i * .012f); }
    public override void Step(float dt) { if (Age > Hang + Fly + Count * .012f + .05f) Done = true; }
    protected override void Paint(Ink k)
    {
        for (var pass = 0; pass < 2; pass++)
            foreach (var (off, r, delay) in _d)
            {
                var p0 = _a + off * Ease.Out(Age / .11f) + new Vector2(0, MathF.Sin(Age * 9 + delay * 300) * 4); var t = (Age - Hang - delay) / Fly; if (t >= 1) continue; var c = pass == 0 ? Pal.Ink : Pal.Blood; var g = pass == 0 ? 2.4f : 0;
                if (t <= 0) { k.Drop(p0, Vector2.Down, r, 1.3f, c, g); if (pass == 1) k.Oval(p0 + new Vector2(-.3f, -.3f) * r, r * .3f, r * .24f, Pal.Bone); continue; }
                var mid = (p0 + _b) / 2 + new Vector2(0, -150 + off.Y * .7f); Vector2 Q(float s) => p0.Lerp(mid, s).Lerp(mid.Lerp(_b, s), s); var h = Ease.In(t) * .5f + t * .5f; _line.Clear(); for (var i = 0; i <= 8; i++) _line.Add(Q(Math.Max(0, h - .16f * (1 - i / 8f)))); k.Band(_line, u => r * .8f * u, c, g);
            }
    }
}

/// <summary>追血：血迹一滩滩落在地上，三道血影贴着地追过去，扎进敌人。</summary>
internal sealed class Chase : Fx
{
    public required Vector2 From, To;
    public required float Floor, Lead;
    private Vector2 _a, _b; private float _f;
    private readonly List<Vector2> _line = [];
    private const float Tail = .28f;
    public override void Start() { _a = L(From); _b = L(To); _f = L(new Vector2(From.X, Floor)).Y; }
    public override void Step(float dt) { if (Age > Lead + .5f) Done = true; }
    protected override void Paint(Ink k)
    {
        for (var i = 0; i < 6; i++) { var u = (i + .6f) / 6.5f; var s = Ease.Back((Age - Lead * u) / .08f) * (1 - Ease.Span(Age, Lead + .2f, Lead + .5f)); if (s < .05f) continue; var p = new Vector2(Mathf.Lerp(_a.X + 40, _b.X - 40, u), _f - 2 + i % 2 * 9); k.Oval(p, 27 * s, 7 * s, Pal.Ink, 2.4f); k.Oval(p, 27 * s, 7 * s, Pal.Blood); }
        for (var pass = 0; pass < 3; pass++)
            for (var i = 0; i < 3; i++)
            {
                var head = Ease.InOut((Age - i * .012f) / Lead); var tail = Ease.InOut(Ease.Span(Age, Lead * .35f + i * .02f, Lead + Tail)); if (head - tail < .02f) continue; _line.Clear();
                Vector2 b1 = new(_a.X + 160, _f - 30 - i * 34), b2 = new(_b.X - 190, _f - 20 - i * 78); for (var j = 0; j <= 26; j++) { var s = tail + (head - tail) * j / 26; var q = 1 - s; _line.Add(_a * (q * q * q) + b1 * (3 * q * q * s) + b2 * (3 * q * s * s) + _b * (s * s * s)); }
                float Half(float u) => (11 - i * 2) * MathF.Pow(u, 1.2f) * MathF.Min(1, (1 - u) * 8 + .1f); k.Band(_line, u => pass == 2 ? Half(u) * .35f : Half(u), pass == 0 ? Pal.Ink : pass == 1 ? Pal.Blood : Pal.Pink, pass == 0 ? 2.6f : 0);
            }
    }
}

/// <summary>久候：等到头，一线刀光横过，隔一瞬血才溅开。</summary>
internal sealed class StillCut : Fx
{
    public required Vector2 At;
    public float Power = 1;
    private Vector2 _at;
    public override void Start() => _at = L(At);
    public override void Step(float dt) { if (Age > .34f) Done = true; }
    protected override void Paint(Ink k)
    {
        var open = Ease.Out(Age / .04f); var w = 7 * MathF.Sqrt(Power) * (1 - Ease.Span(Age, .1f, .34f)); var d = Stage.Dir(-.09f); k.Needle(_at, d, 760 * open, w, Pal.Ink, 3.4f); k.Needle(_at, d, 760 * open, w, Pal.Bone); if (w > 3) k.Needle(_at, d, 700 * open, w * .35f, Pal.Rose);
    }
}
