namespace EntelechiaFX;

/// <summary>
/// 绯红壁合：场面暗下来，两把血凝成的镰刃悬在敌阵两侧，交替横扫；
/// 最后一击两刃同时合拢成一轮满月，一瞬间只剩墨色和刀口，随后花瓣炸开。
/// </summary>
internal sealed class Convergence : Fx
{
    public required Vector2 Center;
    public required float Floor, Reach;

    private sealed class Blade { public float Side, Form, Hide; }
    private readonly Blade[] _blades = [new() { Side = -1 }, new() { Side = 1 }];
    private readonly Petals _petals = new();
    private readonly Drops _drops = new();
    private readonly List<Vector2> _arc = [];
    private Veil? _veil;
    private ColorRect? _black;
    private Vector2 _c;
    private float _clash = -1, _end = -1, _swirl;

    public override void Start()
    {
        _c = L(Center);
        _veil = Stage.Play(new Veil(), back: true);
        _black = new ColorRect { Size = new(8000, 6000), Position = _c - new Vector2(4000, 3000), Color = Pal.Ink with { A = 0 }, MouseFilter = Control.MouseFilterEnum.Ignore, ShowBehindParent = true };
        Node.AddChild(_black);
        Sound.Play("gather");
    }

    /// <summary>第 i 下横扫开始。</summary>
    public void Swing(int i, bool last, float lead)
    {
        const float sweep = .15f;
        var delay = Math.Max(0, lead - sweep * .5f);
        if (last)
        {
            foreach (var b in _blades) b.Hide = delay + 9;
            foreach (var m in (bool[])[false, true])
                Stage.Play(new Slash { Center = Center, Radius = Reach * 1.02f, Tilt = m ? -MathF.PI / 2 : MathF.PI / 2, Span = 1.62f, Width = .30f, Flat = 1, Delay = delay, Sweep = sweep, Linger = .42f, Line = 6, Cue = m ? null : "slash" });
            return;
        }
        var blade = _blades[i % 2]; blade.Hide = delay + .34f;
        var down = i % 4 < 2; // 前两下从上往下掠过身前，后两下从下往上
        Stage.Play(new Slash
        {
            Center = Center + new Vector2(0, down ? -Reach * .16f : Reach * .10f), Radius = Reach * 1.25f, Tilt = (down ? MathF.PI : 0) + blade.Side * .26f, Mirror = blade.Side < 0 == down,
            Span = 1.75f, Flat = .46f, Width = .27f, Delay = delay, Sweep = sweep, Linger = .26f, Line = 5.5f, Cue = "slash", CueVolume = 1,
        });
    }

    /// <summary>最后一击命中。</summary>
    public void Clash()
    {
        _clash = Age;
        _petals.Burst(_c, Reach * .5f, 54, 1500, 21, 2.3f);
        _drops.Spray(_c, -MathF.PI / 2, 1.5f, 30, 1350, 12, L(new Vector2(Center.X, Floor)).Y);
        Sound.Play("clash");
        End();
    }

    /// <summary>这张牌结算完了（敌人可能提前倒光）。</summary>
    public void End() { if (_end < 0) _end = Age; }

    public override void Step(float dt)
    {
        _petals.Step(dt); _drops.Step(dt); _swirl += dt;
        foreach (var b in _blades)
        {
            b.Hide -= dt;
            b.Form = b.Hide > 0 || _end >= 0 ? Math.Max(0, b.Form - dt * 14) : Math.Min(1, b.Form + dt * 3.4f);
        }
        var fade = _end < 0 ? 0 : Ease.Span(Age, _end + .15f, _end + .75f);
        _veil!.Alpha = .72f * Ease.Out(Age / .3f) * (1 - fade);
        var t = _clash < 0 ? 9 : Age - _clash;
        _black!.Color = t < .075f ? Pal.Ink with { A = .94f } : Pal.Blood with { A = .42f * (1 - Ease.Span(t, .075f, .32f)) };
        if (_end >= 0 && fade >= 1 && !_petals.Any && !_drops.Any) { _veil.Done = true; Done = true; }
        // 卡住的保险：结算没来得及通知也会自己退场
        if (Age > 14) End();
    }

    protected override void Paint(Ink k)
    {
        foreach (var b in _blades) PaintBlade(k, b);
        _drops.Paint(k); _petals.Paint(k);
        if (_clash < 0 || Age - _clash > .3f) return;
        var t = Age - _clash; var open = Ease.Out(t / .05f); var close = 1 - Ease.Span(t, .09f, .3f);
        foreach (var a in (float[])[-.52f, MathF.PI + .52f])
        {
            var dir = Stage.Dir(a);
            k.Needle(_c, dir, Reach * 2.3f * (.5f + .5f * open), 26 * close, Pal.Blood, 7 * close);
            k.Needle(_c, dir, Reach * 2.3f * (.5f + .5f * open), 26 * close, Pal.Bone);
        }
    }

    private void PaintBlade(Ink k, Blade b)
    {
        if (b.Form <= .01f) return;
        // 照她手里那把镰的样子：根部厚、尖端弯下来，刃口在外缘
        var f = Ease.Back(b.Form); var hover = MathF.Sin(_swirl * 2.2f + b.Side) * 9;
        var at = _c + new Vector2(b.Side * Reach * 1.12f, -Reach * .52f + hover); var radius = Reach * .62f;
        _arc.Clear();
        const int n = 30;
        for (var i = 0; i <= n; i++)
        {
            var a = -.55f - 2.0f * i / n * f; // 从外侧肩部弯向敌人上方
            var p = Stage.Dir(a); _arc.Add(at + new Vector2(p.X * b.Side, p.Y) * radius + new Vector2(-b.Side * radius * .35f, radius * .5f));
        }
        float Thick(float u) => radius * .23f * MathF.Pow(1 - u, .62f) * Math.Min(1, u * 9 + .55f);
        // 行进方向的左手边是不是外缘，取决于哪一侧
        void Layer(Func<float, float> outer, Func<float, float> inner, Color c, float grow = 0) { if (b.Side > 0) k.Band(_arc, inner, outer, c, grow); else k.Band(_arc, outer, inner, c, grow); }
        Layer(_ => 0, Thick, Pal.Ink, 5.5f);
        Layer(_ => 0, Thick, Pal.Deep);
        Layer(_ => 0, u => Thick(u) * .66f, Pal.Blood);
        Layer(_ => 0, u => Thick(u) * .30f, Pal.Rose);
        Layer(_ => 0, u => Thick(u) * .13f, Pal.Bone);
        // 血凝成的，刃背还在往下滴
        for (var i = 0; i < 4; i++)
        {
            var u = Mathf.PosMod(_swirl * .9f + i * .27f + b.Side * .1f, 1); var from = _arc[4 + i * 5];
            var p = from + new Vector2(-b.Side * 6, Thick((4 + i * 5) / (float)n) * .9f + u * u * 130); var r = 6.5f * b.Form * (1 - u);
            k.Drop(p, Vector2.Down, r, 1.4f + u, Pal.Ink, 2.2f * b.Form); k.Drop(p, Vector2.Down, r, 1.4f + u, Pal.Blood);
        }
    }
}

/// <summary>压暗背景，角色和敌人仍然亮着。</summary>
internal sealed class Veil : Fx
{
    public float Alpha;
    private ColorRect? _rect;
    public override void Start()
    {
        _rect = new ColorRect { Size = new(8000, 6000), Position = new(-3000, -2500), Color = new Color(.09f, .015f, .04f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        Node.AddChild(_rect);
    }
    public override void Step(float dt) => _rect!.Color = _rect.Color with { A = Alpha };
}
