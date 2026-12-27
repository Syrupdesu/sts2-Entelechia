namespace EntelechiaFX;

/// <summary>带局部坐标的画笔：道具按自己的坐标画，外面只管放在哪、多大、转多少。</summary>
internal readonly struct Pen(Ink k, Vector2 at, Vector2 x, float alpha = 1, float flip = 1)
{
    public readonly Ink K = k;
    public readonly float A = alpha;
    private readonly Vector2 _o = at, _x = x, _y = new Vector2(-x.Y, x.X) * flip;
    private readonly float _flip = flip;
    public float S => _x.Length();
    /// <summary>墨线粗细：小东西细一点，大东西不无限变粗。</summary>
    public float Line => 3.2f * Math.Clamp(S, .45f, 1.15f);
    public Vector2 P(float px, float py) => _o + _x * px + _y * py;
    public Vector2 D(float angle) => (_x * MathF.Cos(angle) + _y * MathF.Sin(angle)).Normalized();

    public Pen At(float px, float py, float turn = 0, float scale = 1, bool mirror = false, float alpha = 1)
    {
        var (s, c) = MathF.SinCos(turn); var x = (_x * c + _y * s) * scale;
        return new Pen(K, P(px, py), mirror ? -x : x, A * alpha, mirror ? -_flip : _flip);
    }

    private static readonly Vector2[] Buf = new Vector2[96];
    private Span<Vector2> Pts(ReadOnlySpan<float> xy) { for (var i = 0; i < xy.Length / 2; i++) Buf[i] = P(xy[i * 2], xy[i * 2 + 1]); return Buf.AsSpan(0, xy.Length / 2); }
    private Color C(Color c) => c with { A = c.A * A };

    /// <summary>描边加填色。</summary>
    public void F(Color c, params ReadOnlySpan<float> xy) { var p = Pts(xy); K.Fill(p, C(Pal.Ink), Line); K.Fill(p, C(c)); }
    /// <summary>只填色。</summary>
    public void N(Color c, params ReadOnlySpan<float> xy) => K.Fill(Pts(xy), C(c));

    private Span<Vector2> Round(float cx, float cy, float rx, float ry)
    {
        var n = Math.Max(rx, ry) * S > 30 ? 56 : 18;
        for (var i = 0; i < n; i++) { var (s, c) = MathF.SinCos(MathF.Tau * i / n); Buf[i] = P(cx + c * rx, cy + s * ry); }
        return Buf.AsSpan(0, n);
    }
    public void O(Color c, float cx, float cy, float rx, float ry) { var p = Round(cx, cy, rx, ry); K.Fill(p, C(Pal.Ink), Line); K.Fill(p, C(c)); }
    public void Q(Color c, float cx, float cy, float rx, float ry) => K.Fill(Round(cx, cy, rx, ry), C(c));

    private List<Vector2> List(ReadOnlySpan<float> xy) { var l = new List<Vector2>(xy.Length / 2); for (var i = 0; i < xy.Length / 2; i++) l.Add(P(xy[i * 2], xy[i * 2 + 1])); return l; }
    /// <summary>描边的线。</summary>
    public void L(Color c, float half, params ReadOnlySpan<float> xy) => L(c, half, List(xy));
    public void L(Color c, float half, List<Vector2> p) { var w = half * S; K.Band(p, _ => w, C(Pal.Ink), Line); K.Band(p, _ => w, C(c)); }
    /// <summary>不描边的线。</summary>
    public void M(Color c, float half, params ReadOnlySpan<float> xy) => M(c, half, List(xy));
    public void M(Color c, float half, List<Vector2> p) { var w = half * S; K.Band(p, _ => w, C(c)); }

    /// <summary>椭圆弧上的点。</summary>
    public List<Vector2> Arc(float cx, float cy, float rx, float ry, float a0, float a1, int n = 24)
    {
        var l = new List<Vector2>(n + 1);
        for (var i = 0; i <= n; i++) { var (s, c) = MathF.SinCos(a0 + (a1 - a0) * i / n); l.Add(P(cx + c * rx, cy + s * ry)); }
        return l;
    }
    /// <summary>三点弯成的曲线。</summary>
    public List<Vector2> Bend(float ax, float ay, float bx, float by, float cx, float cy, int n = 22)
    {
        Vector2 a = P(ax, ay), b = P(bx, by), c = P(cx, cy); var l = new List<Vector2>(n + 1);
        for (var i = 0; i <= n; i++) { var u = i / (float)n; l.Add(a.Lerp(b, u).Lerp(b.Lerp(c, u), u)); }
        return l;
    }
    public void Star(float cx, float cy, float r, Color c, float turn = 0) { if (r * S < 2) return; K.Star(P(cx, cy), r * S, turn, C(Pal.Ink), Line); K.Star(P(cx, cy), r * S, turn, C(c)); }
    public void Rose(float cx, float cy, float r, int tint = 0, float turn = .5f) => K.Rose(P(cx, cy), r * S, turn, Pal.Roses[tint % 3], Math.Max(1.6f, Line * .8f));
    public void Flame(float cx, float cy, float h, float w, float phase) { if (h * S > 3) K.Flame(P(cx, cy), h * S, w * S, phase, Math.Min(2.4f, Line * .8f)); }
}

/// <summary>一小段演出：在某处摆出一件道具，到点收走。大多数技能和能力牌都用它。</summary>
internal sealed class Act : Fx
{
    /// <summary>屏幕坐标。</summary>
    public required Vector2 At;
    public required Action<Act, Pen> Draw;
    public float Life = .8f, In = .16f, Out = .15f;
    /// <summary>到了某个时刻做一件事。</summary>
    public (float T, Action<Act> Do)[] Cues = [];
    /// <summary>一直留着，直到它返回假（<see cref="Life"/> 是最短的时间）。</summary>
    public Func<bool>? While;
    public readonly Petals Petals = new() { Light = (Pal.Rose, Pal.Pink, Pal.Bone), PaleEvery = 2 };
    public readonly Drops Drops = new();
    private int _cue;
    private float _end;
    private Vector2 _at;

    public override void Start() { _at = L(At); _end = While == null ? Life : float.MaxValue; }
    /// <summary>屏幕上的一点在这段演出里的坐标。</summary>
    public Vector2 To(Vector2 g) => L(g) - _at;

    /// <summary>0 到 1 弹出来，最后缩回 0。</summary>
    public float Pop => Ease.Back(Age / In) * (1 - Close);
    public float Open => Ease.Out(Age / In) * (1 - Close);
    public float Close => Ease.In(Ease.Span(Age, _end - Out, _end));
    /// <summary>从 a 秒到 b 秒的进度。</summary>
    public float U(float a, float b) => Ease.Span(Age, a, b);
    /// <summary>晚 <paramref name="delay"/> 秒弹出来的那一件。</summary>
    public float Late(float delay) => Age < delay ? 0 : Ease.Back((Age - delay) / In) * (1 - Close);

    private readonly List<(Sprite2D S, float A)> _halos = [];
    /// <summary>一团柔光（相加混合），跟着道具一起亮起、熄掉。</summary>
    public void Halo(float x, float y, float size, Color c) => _halos.Add((Glow(_at + new Vector2(x, y), size, c with { A = 0 }), c.A));

    public void Burst(float x, float y, int n, float fast = 420, float size = 15, float life = 1.1f, float angle = -MathF.PI / 2, float fan = 2.4f) => Petals.Burst(_at + new Vector2(x, y), 18, n, fast, size, life, angle, fan);
    public void Spray(float x, float y, int n, float fast = 420, float size = 7, float floor = 0, float angle = -MathF.PI / 2, float fan = 1.3f) => Drops.Spray(_at + new Vector2(x, y), angle, fan, n, fast, size, _at.Y + floor);

    public override void Step(float dt)
    {
        while (_cue < Cues.Length && Age >= Cues[_cue].T) Cues[_cue++].Do(this);
        if (While != null && _end == float.MaxValue && Age > Life - Out && (!While() || Age > 90)) _end = Age + Out;
        foreach (var (g, a) in _halos) g.Modulate = g.Modulate with { A = a * Open * (1 + .06f * MathF.Sin(Age * 23) + .05f * MathF.Sin(Age * 13)) };
        Petals.Step(dt); Drops.Step(dt);
        if (Age > _end && !Petals.Any && !Drops.Any) Done = true;
    }

    protected override void Paint(Ink k)
    {
        if (Age < _end) Draw(this, new Pen(k, _at, Vector2.Right));
        Drops.Paint(k); Petals.Paint(k);
    }
}

/// <summary>血珠从胸口飞进左下角的能量，用在换能量的牌上。</summary>
internal sealed class ToEnergy : Fx
{
    public required Vector2 From, To;
    public int Count = 3;
    public float Delay;
    private Vector2 _a, _b;
    private readonly List<Vector2> _line = [];
    private const float Time = .34f;
    public override void Start() { _a = L(From); _b = L(To); }
    public override void Step(float dt) { if (Age > Delay + Time + Count * .06f + .25f) Done = true; }

    /// <summary>只给自己看：别人的能量不在这块屏幕上。</summary>
    public static void From_(Player p, Vector2 at, int count, float delay = 0)
    {
        if (Stage.Room?.Ui is not { } ui || !MegaCrit.Sts2.Core.Context.LocalContext.IsMe(p.Creature)) return;
        Stage.Play(new ToEnergy { From = at, To = ui.EnergyCounterContainer.GetGlobalTransform() * new Vector2(64, 64), Count = count, Delay = delay }, on: ui);
    }

    protected override void Paint(Ink k)
    {
        var t0 = Age - Delay;
        for (var i = 0; i < Count; i++)
        {
            var t = (t0 - i * .06f) / Time; if (t is <= 0 or >= 1) continue;
            var mid = (_a + _b) / 2 + new Vector2(-60 - 70 * i, -150 + 60 * i); Vector2 Q(float s) => _a.Lerp(mid, s).Lerp(mid.Lerp(_b, s), s);
            var h = Ease.InOut(t); _line.Clear(); for (var j = 0; j <= 10; j++) _line.Add(Q(Math.Max(0, h - .22f * (1 - j / 10f))));
            k.Band(_line, u => 6 * u, Pal.Ink, 2.2f); k.Band(_line, u => 6 * u, Pal.Blood);
            var p = Q(h); var d = (Q(Math.Min(1, h + .02f)) - Q(h - .02f)).Normalized();
            k.Drop(p, d, 10, 1.7f, Pal.Ink, 2.4f); k.Drop(p, d, 10, 1.7f, Pal.Blood); k.Oval(p + new Vector2(-2.6f, -3), 2.8f, 2.2f, Pal.Bone);
        }
        var r = Ease.Span(t0, Time, Time + .28f); if (r is <= 0 or >= 1) return;
        _line.Clear(); for (var i = 0; i <= 36; i++) _line.Add(_b + Stage.Dir(MathF.Tau * i / 36) * (56 + 26 * Ease.Out(r)));
        k.Band(_line, _ => 6 * (1 - r), Pal.Ink, 2 * (1 - r)); k.Band(_line, _ => 6 * (1 - r), Pal.Rose);
    }
}
