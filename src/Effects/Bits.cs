namespace EntelechiaFX;

/// <summary>一群血滴：甩出去、拖尾、落地成渍。</summary>
internal sealed class Drops
{
    private struct D { public Vector2 P, V; public float R, Age, Life, Floor; public bool Down; }
    private readonly List<D> _all = [];
    public float Gravity = 1500, Drag = 1.6f;
    public bool Any => _all.Count > 0;

    public void Spray(Vector2 at, float angle, float fan, int count, float fast, float size, float floor)
    {
        for (var i = 0; i < count; i++)
        {
            var speed = fast * (.25f + .75f * MathF.Pow(Stage.R(0, 1), .7f));
            _all.Add(new D { P = at, V = Stage.Dir(angle + Stage.R(-fan, fan)) * speed, R = size * Stage.R(.35f, 1), Life = Stage.R(.5f, .8f), Floor = floor + Stage.R(-6, 16) });
        }
    }

    public void Step(float dt)
    {
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var d = _all[i]; d.Age += dt;
            if (!d.Down)
            {
                d.V *= MathF.Exp(-Drag * dt); d.V.Y += Gravity * dt; d.P += d.V * dt;
                if (d.P.Y >= d.Floor && d.V.Y > 0) { d.P.Y = d.Floor; d.Down = true; d.Age = 0; }
                else if (d.Age > 1.6f) { _all.RemoveAt(i); continue; }
            }
            else if (d.Age > d.Life) { _all.RemoveAt(i); continue; }
            _all[i] = d;
        }
    }

    public void Paint(Ink k)
    {
        // 先画完所有墨线再填色，贴在一起的血滴会连成一片
        foreach (var d in _all) One(k, d, Pal.Ink, 2f);
        foreach (var d in _all) One(k, d, Pal.Blood, 0);
        foreach (var d in _all) if (!d.Down && d.R > 4) k.Oval(d.P + new Vector2(-.25f, -.3f) * d.R, d.R * .28f, d.R * .22f, Pal.Rose);
    }

    private static void One(Ink k, D d, Color c, float grow)
    {
        if (d.Down)
        {
            var fade = Ease.Clamp((d.Life - d.Age) / .25f); var spread = 1.2f + .8f * Ease.Out(d.Age / .12f);
            k.Oval(d.P, d.R * spread, d.R * spread * .3f, c with { A = fade }, grow);
        }
        else k.Drop(d.P, d.V.Normalized(), d.R, 1.1f + Math.Min(2.6f, d.V.Length() / 420), c, grow);
    }
}

/// <summary>一群玫瑰花瓣：先被气浪推开，再打着旋飘落。</summary>
internal sealed class Petals
{
    private struct P { public Vector2 At, V; public float Angle, Spin, Flip, FlipSpeed, Size, Age, Life; public bool Pale; }
    private readonly List<P> _all = [];
    public bool Any => _all.Count > 0;
    /// <summary>浅色那几片的颜色：背面、正面、亮部。</summary>
    public (Color Back, Color Face, Color Light) Light = (Pal.Deep, Pal.Rose, Pal.Bone);
    /// <summary>几片里有一片是浅色的。</summary>
    public int PaleEvery = 4;

    public void Burst(Vector2 at, float radius, int count, float fast, float size, float life, float angle = 0, float fan = MathF.PI)
    {
        for (var i = 0; i < count; i++)
        {
            var dir = Stage.Dir(angle + Stage.R(-fan, fan));
            _all.Add(new P
            {
                At = at + dir * Stage.R(0, radius), V = dir * fast * Stage.R(.25f, 1), Angle = Stage.R(0, MathF.Tau), Spin = Stage.R(-5, 5),
                Flip = Stage.R(0, MathF.Tau), FlipSpeed = Stage.R(3, 8), Size = size * Stage.R(.6f, 1.1f), Life = life * Stage.R(.65f, 1), Pale = Stage.Rng.Next(PaleEvery) == 0,
            });
        }
    }

    public void Step(float dt)
    {
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var p = _all[i]; p.Age += dt;
            if (p.Age > p.Life) { _all.RemoveAt(i); continue; }
            p.V *= MathF.Exp(-3.4f * dt);
            p.V += new Vector2(MathF.Sin(p.Age * 3 + p.Flip) * 160, 210) * dt;
            p.At += p.V * dt; p.Angle += p.Spin * dt; p.Flip += p.FlipSpeed * dt;
            _all[i] = p;
        }
    }

    public void Paint(Ink k)
    {
        foreach (var p in _all)
        {
            var a = Ease.Clamp((p.Life - p.Age) / .35f); var turn = MathF.Cos(p.Flip); var s = p.Size * (.4f + .6f * Ease.Out(p.Age / .15f));
            k.Petal(p.At, p.Angle, s, turn, Pal.Ink with { A = a }, 1.8f);
            k.Petal(p.At, p.Angle, s, turn, (p.Pale ? turn < 0 ? Light.Back : Light.Face : turn < 0 ? Pal.Deep : Pal.Blood) with { A = a });
            if (turn > .2f) k.Petal(p.At + Stage.Dir(p.Angle) * s * .18f, p.Angle, s * .55f, turn, (p.Pale ? Light.Light : Pal.Rose) with { A = a });
        }
    }
}
