namespace EntelechiaFX;

/// <summary>
/// 灵与欲的惜别：天地对半分成蓝与红。每吹熄一支烛，升起一对火，一朵是灵、一朵是欲；
/// 它们互相绕着扑向敌人，最后一对撞上时两半合拢。
/// </summary>
internal sealed class Parting : Fx
{
    public required int Total;
    /// <summary>敌人胸口（屏幕坐标），决定从哪里分开。</summary>
    public required Vector2 Me, Foe;

    private sealed class Pair { public Vector2 P, Home, A, B; public float Age, Go = -1, Phase; public bool Last, Hit; public float Floor; public Vector2 Screen; }
    private readonly List<Pair> _all = [];
    private readonly List<Vector2> _path = [];
    private Split? _split;
    private int _born, _struck;
    private float _end = -1;
    private const float Dash = .1f, Tail = .16f;

    public override void Start() => _split = Stage.Play(new Split { At = new((Me.X + Foe.X) / 2, Me.Y) }, back: true, under: true);

    /// <summary>一支烛被吹熄（屏幕坐标）。</summary>
    public void Release(Vector2 from)
    {
        var i = _born++; var me = L(Me) + new Vector2(20, 0); var a = -MathF.PI / 2 + ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2) * .38f + .25f;
        _all.Add(new Pair { P = L(from), Home = me + Stage.Dir(a) * new Vector2(255, 245), Phase = i * 1.3f });
        Sound.Play("snuff");
    }

    /// <summary>伤害落下：等得最久的一对扑过去。</summary>
    public void Strike(Vector2 to, float floor)
    {
        if (_all.FirstOrDefault(p => p.Go < 0) is not { } s) return;
        s.Go = 0; s.A = s.P; s.B = L(to); s.Screen = to; s.Floor = floor; s.Last = ++_struck >= Total;
    }

    public void End() { if (_end < 0) _end = Age; }

    public override void Step(float dt)
    {
        foreach (var p in _all)
        {
            p.Age += dt;
            if (p.Go < 0) { p.P = p.P.Lerp(p.Home + new Vector2(0, MathF.Sin(p.Age * 4 + p.Phase) * 6), 1 - MathF.Exp(-9 * dt)); continue; }
            p.Go += dt;
            if (p.Hit || p.Go < Dash * .8f) continue;
            p.Hit = true;
            Stage.Play(new PartingHit { At = p.Screen, Floor = p.Floor, Last = p.Last });
            if (!p.Last) continue;
            _split?.Close(); Sound.Play("blaze");
            MegaCrit.Sts2.Core.Nodes.NGame.Instance?.ScreenShake(MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeStrength.Medium, MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeDuration.Normal);
        }
        _all.RemoveAll(p => p.Go > Dash + Tail || _end >= 0 && p.Go < 0 && Age > _end + .5f);
        if (Age > 20) End(); // 保险
        if (_end >= 0 && _all.Count == 0) { _split?.Close(); Done = true; }
    }

    protected override void Paint(Ink k)
    {
        foreach (var p in _all)
        {
            if (p.Go < 0)
            {
                var s = Ease.Back(p.Age / .22f); var spin = p.Age * 5 + p.Phase; var d = new Vector2(MathF.Cos(spin) * 27, MathF.Sin(spin) * 9) * s;
                var soulFirst = d.Y < 0;
                for (var i = 0; i < 2; i++) { var soul = i == 0 == soulFirst; for (var layer = 0; layer < 4; layer++) k.Flame(p.P + (soul ? d : -d), 92 * s, 24 * s, p.Age * 11 + (soul ? 0 : 2), 3f, layer, soul ? Pal.SoulFire : Pal.FleshFire); }
                continue;
            }
            var head = Ease.InOut(p.Go / Dash); var tail = Ease.Span(p.Go, .05f, Dash + Tail); if (head - tail < .02f) continue;
            var mid = (p.A + p.B) / 2 + new Vector2(0, 170); var big = p.Last ? 1.5f : 1;
            foreach (var soul in (bool[])[true, false])
            {
                _path.Clear();
                for (var i = 0; i <= 26; i++)
                {
                    var s = tail + (head - tail) * i / 26; var at = p.A.Lerp(mid, s).Lerp(mid.Lerp(p.B, s), s); var dir = (mid.Lerp(p.B, s) - p.A.Lerp(mid, s)).Normalized();
                    _path.Add(at + new Vector2(-dir.Y, dir.X) * MathF.Sin(s * 9.5f + p.Phase) * 44 * MathF.Sin(MathF.Min(1, s * 1.1f) * MathF.PI) * (soul ? 1 : -1));
                }
                var c = soul ? Pal.SoulFire : Pal.FleshFire; float Half(float u) => 13 * big * u * Math.Min(1, (1 - u) * 7 + .25f);
                k.Band(_path, Half, c[0], 3); k.Band(_path, Half, c[1]); k.Band(_path, u => Half(u) * .6f, c[2]); k.Band(_path, u => Half(u) * .26f, c[3]);
            }
        }
    }
}

/// <summary>背景分成两半：她这边是褪色的蓝，敌人那边是绯红。</summary>
internal sealed class Split : Fx
{
    public required Vector2 At;
    private Vector2 _at;
    private float _close = -1;
    public override void Start() => _at = L(At);
    public void Close() { if (_close < 0) _close = Age; }
    public override void Step(float dt) { if (_close >= 0 && Age > _close + .7f) Done = true; }

    protected override void Paint(Ink k)
    {
        var open = Ease.Out(Age / .32f); var fade = _close < 0 ? 1 : 1 - Ease.Span(Age, _close + .22f, _close + .7f);
        var lean = new Vector2(330, -1500); // 分界线微微倾斜，像刀口
        var far = 3200f; var gap = far * (1 - open);
        ReadOnlySpan<Vector2> left = [_at + lean + new Vector2(-gap, 0), _at - lean + new Vector2(-gap, 0), _at - lean + new Vector2(-gap - far, 0), _at + lean + new Vector2(-gap - far, 0)];
        ReadOnlySpan<Vector2> right = [_at + lean + new Vector2(gap, 0), _at - lean + new Vector2(gap, 0), _at - lean + new Vector2(gap + far, 0), _at + lean + new Vector2(gap + far, 0)];
        k.Fill(left, new Color("222b6b") with { A = .74f * fade }); k.Fill(right, new Color("7c1430") with { A = .74f * fade });
        if (open < .97f) return;
        // 合拢的一瞬，分界线整条亮起来
        var hot = _close < 0 ? 0 : 1 - Ease.Span(Age, _close, _close + .3f); var w = 3.5f + 34 * hot; Vector2[] line = [_at + lean, _at, _at - lean];
        k.Band(line, _ => w, Pal.Ink with { A = fade }, 5); k.Band(line, _ => w, Pal.Bone with { A = fade });
    }
}

/// <summary>一对火撞上敌人：蓝红两道刀口交叉，炸开两色花瓣。</summary>
internal sealed class PartingHit : Fx
{
    public required Vector2 At;
    public required float Floor;
    public bool Last;
    private readonly Petals _petals = new() { Light = (Pal.SoulDeep, Pal.Soul, Pal.SoulPale), PaleEvery = 2 };
    private Vector2 _at;

    public override void Start() { _at = L(At); _petals.Burst(_at, 24, Last ? 40 : 7, Last ? 1300 : 620, Last ? 20 : 14, Last ? 2 : 1); }
    public override void Step(float dt) { _petals.Step(dt); if (Age > .35f && !_petals.Any) Done = true; }

    protected override void Paint(Ink k)
    {
        _petals.Paint(k); var end = Last ? .34f : .2f; if (Age > end) return;
        var open = Ease.Out(Age / .05f); var close = 1 - Ease.Span(Age, .07f, end); var half = (Last ? 430 : 165) * (.4f + .6f * open); var w = (Last ? 24 : 12) * close;
        foreach (var (a, rim, core) in ((float, Color, Color)[])[(-.95f, Pal.SoulDeep, Pal.SoulPale), (-MathF.PI + .95f, Pal.Deep, Pal.Bone)])
        {
            k.Needle(_at, Stage.Dir(a), half, w, Pal.Ink, 7 * close); k.Needle(_at, Stage.Dir(a), half, w, rim, 3.5f * close); k.Needle(_at, Stage.Dir(a), half, w * .8f, core);
        }
    }
}
