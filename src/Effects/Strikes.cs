using Entelechia.Cards;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace EntelechiaFX;

/// <summary>六足践踏：借出机械足，两侧高举，一起砸下。</summary>
internal sealed class TrampleStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private int _struck = -1;
    protected override void Wind() => Aura.Ensure(Card.Owner)?.Stomp(Stage.Lead);
    protected override void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        Mark(c); Stage.Play(new Stomp { At = Stage.Feet(n), Width = Stage.Size(n).X, Power = Math.Min(1.25f, Power) });
        if (_struck != Index) { _struck = Index; Sound.Play("stomp"); }
    }
}

/// <summary>镰抵咽喉。</summary>
internal sealed class ThroatStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    // 血镰回旋多出来的那几下照常挥
    protected override void Wind()
    {
        if (Index > 0 || Foes.Select(Stage.Of).FirstOrDefault(n => n != null) is not { } n) { base.Wind(); return; }
        Angle = -.5f; Stage.Play(new Throat { At = Stage.Chest(n) + new Vector2(-10, -Stage.Size(n).Y * .16f), Lead = Math.Max(.05f, Stage.Lead) }); Sound.Play("slash", .55f, .05f);
    }
}

/// <summary>血流成河。</summary>
internal sealed class FloodStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private Flood? _flood;
    // 第一刀照常；后面的浪一道追着一道，不管几段，加起来都在一秒半上下
    public override float Pace => Index < 1 ? 1 : Math.Clamp(1.4f / Math.Max(1, Total - 1) / .43f, .35f, .65f);
    protected override void Wind()
    {
        if (Index == 0) base.Wind(); // 起手一刀放出血来，之后都是浪
        if (Group() is not { } g || Stage.Of(Card.Owner.Creature) is not { } me) return;
        _flood ??= new Flood(new Vector2(Stage.Feet(me).X, g.Floor), g.Center, g.Half); _flood.Push(Index, Stage.Lead * Pace);
    }
    protected override void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        if (Index == 0) { base.Land(c); return; }
        Mark(c); _flood?.Break(Stage.Chest(n), Stage.Feet(n).Y);
    }
    public override void Finish() => _flood?.End();
}

/// <summary>遗信。</summary>
internal sealed class LetterStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Group() is not { } g || Stage.Of(Card.Owner.Creature) is not { } me) return;
        Stage.Play(new ThrownLetter { From = Stage.Chest(me) + new Vector2(40, -20), To = g.Center, Time = Math.Max(.05f, Stage.Lead) }); Sound.Play("throw", .7f);
    }
    protected override void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        Mark(c); Stage.Play(new Unsealed { At = Stage.Chest(n), Power = Power }); Sound.Play("letter");
    }
}

/// <summary>不速之客：刀从敌人背后来。</summary>
internal sealed class GuestStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Group() is not { } g || Foes.Select(Stage.Of).FirstOrDefault(n => n != null) is not { } n) { base.Wind(); return; }
        var lead = Math.Max(.06f, Stage.Lead); const float sweep = .13f, bulge = MathF.PI - .35f; var r = 200 * MathF.Sqrt(Power);
        Stage.Play(new Door { At = Stage.Feet(n), Tall = Stage.Size(n).Y, Lead = lead }, back: true);
        Stage.Play(new Slash { Center = g.Center + new Vector2(0, -26) - Stage.Dir(bulge) * r * .8f, Radius = r, Tilt = bulge + MathF.PI / 2, Mirror = true, Flat = .95f, Span = 1.5f, Width = .37f, Delay = Math.Max(0, lead - sweep * .5f), Sweep = sweep, Cue = "slash" });
        Angle = bulge - MathF.PI / 2;
    }
}

// ───────────── 以下都照卡图来 ─────────────

/// <summary>萃取。</summary>
internal sealed class ExtractStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Group() is not { } g || Me is not { } me) { base.Wind(); return; }
        Angle = MathF.PI + .5f; Stage.Play(new Lash { From = Stage.Chest(me) + new Vector2(30, -20), To = g.Center, Lead = Math.Max(.06f, Stage.Lead) }); Sound.Play("throw", .7f);
    }
    protected override void Land(Creature c) { base.Land(c); if (Index == 0) Sound.Play("stab", .8f); }
}

/// <summary>玫影：两道并排的刀光，身后一朵玫瑰的影子跟着开、跟着散。</summary>
internal sealed class RoseShadowStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        base.Wind(); if (Foe is not { } n) return; var at = Stage.Chest(n); var i = Index;
        Stage.Play(new Slash { Center = at + new Vector2(-46, 40) - Stage.Dir(i % 2 == 0 ? -.3f : .42f) * 168, Radius = 176, Tilt = (i % 2 == 0 ? -.3f : .42f) + MathF.PI / 2, Mirror = i % 2 == 1, Flat = .95f, Span = 1.4f, Width = .16f, Delay = Math.Max(0, Stage.Lead - .03f), Sweep = .13f });
        if (i == 0) Stage.Play(new Act { At = at + new Vector2(0, -10), Life = Stage.Lead + .62f, In = .2f, Draw = (a, p) => p.K.Rose(p.P(0, 0), 142 * a.Pop, .4f + 1.5f * Ease.Out(a.Age / .5f), (new Color("8f1029"), new Color("4a0a1c")), 4), Cues = [(Stage.Lead + .46f, a => a.Burst(0, 0, 12, 720, 18, 1.2f, 0, MathF.PI))] }, back: true);
    }
}

/// <summary>清扫痕迹：贴地一扫，灰尘和血迹一起扫走。</summary>
internal sealed class SweepStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private static readonly (float, float, float)[] Puff = [(-34, 2, 22), (0, -14, 32), (34, 0, 25), (6, 6, 24)];

    protected override void Wind()
    {
        if (Group() is not { } g) return; var lead = Stage.Lead; Angle = -.12f; var r = Math.Clamp(g.Half * 1.5f, 210, 330);
        Stage.Play(new Slash { Center = new Vector2(g.Center.X, g.Floor - 46 - r * .12f), Radius = r, Tilt = MathF.PI - .1f, Mirror = Index % 2 == 0, Flat = .30f, Span = 1.8f, Width = .32f, Delay = Math.Max(0, lead - .07f), Sweep = .15f, Cue = "slash" });
        Stage.Play(new Act { At = new Vector2(g.Center.X, g.Floor), Life = lead + .6f, In = .01f, Draw = (a, p) =>
        {
            for (var i = 0; i < 4; i++)
            {
                var u = Ease.Clamp((a.Age - lead - i * .035f) / .5f); if (u <= 0 || u >= 1) continue;
                var k = Ease.Out(u / .3f) * (1 - Ease.In(Ease.Span(u, .45f, 1))); if (k < .05f) continue;
                var q = p.At(-r * .72f + i * r * .5f + 70 * Ease.Out(u), -12 - (16 + i % 2 * 22) * Ease.Out(u), 0, k * (1.05f + i % 2 * .35f));
                foreach (var (dx, dy, w) in Puff) q.Q(Pal.Ink, dx, dy, w + 4, w * .86f + 4); // 先铺一层墨，再填色，几个圆才连成一团云
                foreach (var (dx, dy, w) in Puff) q.Q(new Color("a99fb4"), dx, dy, w, w * .86f);
                foreach (var (dx, dy, w) in Puff) q.Q(new Color("d9d1e2"), dx - w * .14f, dy - w * .2f, w * .72f, w * .56f);
            }
        } });
    }
}

/// <summary>匆匆一面：一阵风擦身而过，只剩几道速度线和花瓣。</summary>
internal sealed class GlanceStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Group() is not { } g || Me is not { } me) { base.Wind(); return; }
        var lead = Math.Max(.05f, Stage.Lead); var from = Stage.Chest(me).X; var span = g.Center.X + 420 - from; Angle = -.04f; Sound.Play("slash", .75f, .06f);
        Stage.Play(new Act { At = new Vector2(from, g.Center.Y), Life = lead + .4f, In = .01f, Draw = (a, p) =>
        {
            for (var i = 0; i < 7; i++)
            {
                var d = i * .012f; var head = Ease.InOut((a.Age - d) / (lead * 1.5f)); var tail = Ease.InOut(Ease.Span(a.Age, lead * .5f + d, lead + .34f)); if (head - tail < .02f) continue; var y = (i - 3) * 27 + (i % 2) * 8; var w = i == 3 ? 12f : 4.5f + i % 3; float x0 = 40 + span * tail, x1 = 40 + span * head;
                p.K.Needle(p.P((x0 + x1) / 2, y), Vector2.Right, (x1 - x0) / 2, w, Pal.Ink, i == 3 ? 3.4f : 2.2f); p.K.Needle(p.P((x0 + x1) / 2, y), Vector2.Right, (x1 - x0) / 2, w, i == 3 ? Pal.Bone : i % 2 == 0 ? Pal.Rose : new Color("8a78d8"));
            }
        }, Cues = [(lead, a => a.Burst(g.Center.X - from, 0, 7, 700, 16, 1.1f, 0, .5f))] });
    }
}

/// <summary>烛剪：剪刀合上，咔嚓一下。</summary>
internal sealed class SnipStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Foe is not { } n) return; var lead = Math.Max(.05f, Stage.Lead); var flip = Index % 2 == 1; Angle = flip ? 1.1f : -1.1f;
        Stage.Play(new Act { At = Stage.Chest(n) + new Vector2(-118, flip ? -52 : 34), Life = lead + .26f, In = .08f, Draw = (a, p) =>
        {
            var shut = Ease.In(a.U(lead * .45f, lead)); var push = 60 * (1 - Ease.Out(a.Age / lead)); Props.Scissors(p.At(-push, 0, flip ? .38f : -.24f, 1.18f * a.Open), .56f * (1 - shut) + .02f);
            var s = Ease.Back(a.U(lead, lead + .07f)) * (1 - a.U(lead + .1f, lead + .24f)); p.Star(132, flip ? 56 : -32, 58 * s, Pal.Cream, .3f);
        } });
        Sound.Play("stab", .7f, .08f);
    }
}

/// <summary>血线。</summary>
internal sealed class ThreadStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n) { base.Wind(); return; }
        Angle = -.7f; Stage.Play(new Threads { At = Stage.Chest(n), Floor = Stage.Feet(n).Y, Lead = Math.Max(.05f, Stage.Lead) }); Sound.Play("stab", .8f);
    }
}

/// <summary>沉镰：一整把镰刀抡过头顶砸下来，嵌进地里。</summary>
internal sealed class HeavyStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n) { base.Wind(); return; }
        var lead = Math.Max(.06f, Stage.Lead); var at = Stage.Chest(n); Angle = MathF.PI / 2 - .3f;
        Stage.Play(new Act { At = at + new Vector2(-300, 40), Life = lead + .5f, In = .07f, Out = .14f, Draw = (a, p) =>
        {
            var u = a.Age / lead; var turn = u < 1 ? Mathf.Lerp(-1.5f, .84f, Ease.In(u)) : .84f + .06f * MathF.Exp(-(a.Age - lead) * 16) * MathF.Sin((a.Age - lead) * 60);
            Props.Scythe(p.At(0, 0, turn, 1.12f * a.Open).At(0, -330, 0, 1, true));
        } });
        Stage.Play(new Slash { Center = at + new Vector2(-190, 10), Radius = 300, Tilt = .32f, Flat = 1, Span = 1.25f, Width = .24f, Delay = Math.Max(0, lead - .09f), Sweep = .12f, Line = 6, Cue = "slash", CueVolume = 1 });
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return;
        Stage.Play(new Stomp { At = Stage.Feet(n), Width = Stage.Size(n).X, Power = 1.05f }); Sound.Play("stomp", .8f);
        MegaCrit.Sts2.Core.Nodes.NGame.Instance?.ScreenShake(MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeStrength.Weak, MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeDuration.Short);
    }
}

/// <summary>见红：刀过之后，三道口子留在敌人身上，往下淌。</summary>
internal sealed class RedStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return;
        Stage.Play(new Act { At = Stage.Chest(n), Life = .85f, In = .05f, Out = .2f, Draw = (a, p) =>
        {
            var d = Stage.Dir(-.75f); var s = 1 - a.Close;
            for (var i = -1; i <= 1; i++)
            {
                var o = Ease.Out((a.Age - (i + 1) * .025f) / .06f); if (o <= 0) continue; var m = p.P(i * 34, i * 26); p.K.Needle(m, d, (74 - Math.Abs(i) * 14) * o, 9 * s, Pal.Ink, 3 * s); p.K.Needle(m, d, (74 - Math.Abs(i) * 14) * o, 9 * s, Pal.Blood); p.K.Needle(m, d, (54 - Math.Abs(i) * 12) * o, 3.6f * s, Pal.Pink);
                var drip = 44 * Ease.InOut(a.U(.14f + .05f * (i + 1), .7f)); if (drip > 5) { var x = i * 34 - 16; var y = i * 26 + 14; p.L(Pal.Blood, 2.8f * s, x, y, x, y + drip); p.O(Pal.Blood, x, y + drip, 5 * s, 6.5f * s); }
            }
        } });
    }
}

/// <summary>小石榴：她的蝙蝠飞过去，挨个咬一口，再飞走。</summary>
internal sealed class BatStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Group() is not { } g || Me is not { } me) return; var lead = Math.Max(.06f, Stage.Lead); Angle = .35f; var from = Stage.Chest(me) + new Vector2(-10, -150); var to = g.Center + new Vector2(-g.Half * .5f, -34); var off = g.Center + new Vector2(g.Half + 460, -460); Sound.Play("throw", .9f);
        Stage.Play(new Act { At = from, Life = lead + .6f, In = .08f, Out = .1f, Draw = (a, p) =>
        {
            Vector2 A = a.To(to) , B = a.To(g.Center + new Vector2(g.Half + 60, -10)), C = a.To(off); Vector2 at; float tilt;
            if (a.Age < lead) { var u = Ease.InOut(a.Age / lead); at = new Vector2(0, 0).Lerp(new Vector2(A.X * .45f, -130), u).Lerp(new Vector2(A.X * .45f, -130).Lerp(A, u), u); tilt = .35f; }
            else { var u = (a.Age - lead) / .6f; var v = Ease.Clamp(u); at = A.Lerp(B, v).Lerp(B.Lerp(C, v), v); tilt = Mathf.Lerp(.25f, -.7f, v); }
            for (var i = 3; i > 0; i--) p.Q(Pal.Blood with { A = .16f }, at.X - 26 * i, at.Y + 5 * i * tilt, 30 - i * 5, 22 - i * 4);
            Props.Bat(p.At(at.X, at.Y, tilt * .6f, 1.18f), MathF.Sin(a.Age * 46), Math.Abs(a.Age - lead) < .16f);
        } });
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Stage.Of(c) is not { } n) return; Sound.Play("stab", .5f, .1f);
        Stage.Play(new Act { At = Stage.Chest(n), Life = .5f, In = .05f, Draw = (a, p) => { foreach (var x in (float[])[-17, 17]) { p.O(Pal.Deep, x, 0, 8 * a.Pop, 10 * a.Pop); p.L(Pal.Blood, 2.6f * a.Open, x, 6, x, 8 + 34 * Ease.Out(a.U(.05f, .4f))); } } });
    }
}

/// <summary>双镰交错：每一下都是两把刀从两边合拢，最后一下撞出火星。</summary>
internal sealed class CrossStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Foe is not { } n) return; var at = Stage.Chest(n) + new Vector2(0, -14); var r = IsLast ? 216 : 182 + 8 * (Index % 2); var up = Index % 2 == 0 ? 1 : -1; Angle = up * -MathF.PI / 2;
        foreach (var s in (float[])[-1, 1]) { var d = -up * MathF.PI / 2 + s * .82f; Stage.Play(new Slash { Center = at - Stage.Dir(d) * r * 1.15f, Radius = r * 1.25f, Tilt = d + MathF.PI / 2, Mirror = s < 0, Span = .78f, Width = .17f, Delay = Math.Max(0, Stage.Lead - .06f), Sweep = .08f, Linger = .34f, Cue = s < 0 ? "slash" : null, CueVolume = .8f }); } // 两道弧都从目标身上穿过，交成一个 ×
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (!IsLast || Stage.Of(c) is not { } n) return;
        Stage.Play(new Act { At = Stage.Chest(n) + new Vector2(0, -96), Life = .34f, In = .06f, Draw = (a, p) => { p.Star(0, 0, 84 * a.Pop, Pal.Gold, a.Age * 2); p.Star(0, 0, 60 * a.Pop, Pal.Gold, a.Age * 2 + .78f); p.Star(0, 0, 42 * a.Pop, Colors.White, a.Age * 2 + .3f); } });
    }
}

/// <summary>起舞：一圈圈刀光绕着敌阵转，越转越高，花瓣跟着飞。</summary>
internal sealed class TwirlStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Group() is not { } g) return; var r = Math.Clamp(g.Half * 1.3f, 230, 560); var y = g.Floor - 60 - Index % 4 * 46; Angle = Index % 2 == 0 ? -.2f : MathF.PI + .2f;
        Stage.Play(new Slash { Center = new Vector2(g.Center.X, y), Radius = r, Tilt = Index * 1.1f % .3f, Mirror = Index % 2 == 1, Flat = .34f, Span = 3.05f, Width = .22f, Delay = Math.Max(0, Stage.Lead - .1f), Sweep = .19f, Linger = .26f, Cue = "slash" });
        if (Index % 2 == 0) Stage.Play(new Act { At = new Vector2(g.Center.X, y + 10), Life = .75f, Draw = (a, p) => Skills.Swirl(a, p, r * .8f, r * .24f, 9, 8) });
    }
}

/// <summary>坠镰：镰刀一把把从天上掉下来，插在敌人身上，全部落完才消失。</summary>
internal sealed class FallStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private bool _done;
    protected override void Wind()
    {
        if (Foe is not { } n) return; var lead = Math.Max(.05f, Stage.Lead); var i = Index; var mirror = i % 2 == 1; var x = (i % 3) switch { 0 => -36, 1 => 44, _ => 4 } + Stage.R(-8, 8); Angle = MathF.PI / 2 + (mirror ? .3f : -.3f); var lean = .2f + .1f * (i % 3);
        Stage.Play(new Act { At = Stage.Chest(n) + new Vector2(x, 26 - i % 3 * 16), Life = lead + .3f, In = .03f, Out = .16f, While = () => !_done, Draw = (a, p) =>
        {
            var u = Ease.In(a.Age / lead); var quiver = .05f * MathF.Exp(-MathF.Max(0, a.Age - lead) * 11) * MathF.Sin(a.Age * 55); var s = 1 - a.Close; if (s < .05f) return;
            if (u < 1) foreach (var dx in (float[])[-34, 6, 40]) p.K.Needle(p.P(dx + (mirror ? 1 : -1) * 60 * (1 - u), -900 * (1 - u) - 420), Vector2.Down, 190, 4, Pal.SoulPale with { A = .8f });
            Props.Scythe(p.At((mirror ? 1 : -1) * 120 * (1 - u), -900 * (1 - u), (mirror ? -1 : 1) * lean + quiver, .84f * s).At(0, 0, MathF.PI, 1, mirror), .5f * a.U(lead, lead + .2f));
        }, Cues = [(lead, _ => Sound.Play("stab", .95f, .1f))] });
    }
    public override void Finish() => _done = true;
}

/// <summary>借火：手里每支烛的火都飞过去，点着这一刀。</summary>
internal sealed class FlameStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private int _lit;
    protected override void Wind()
    {
        base.Wind(); if (Index > 0 || Foe is not { } n || Aura.Of(Card.Owner.Creature) is not { } aura) return;
        foreach (var c in Candle.InHand(Card.Owner)) if (aura.Flare(c) is { } from) { _lit++; Stage.Play(new Ember { From = from })?.Aim([Stage.Chest(n)]); }
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return;
        Stage.Play(new Fire { At = Stage.Feet(n), Width = Stage.Size(n).X, Tall = Stage.Size(n).Y, Size = Math.Min(1.35f, .7f + .13f * _lit) }); Sound.Play("burn", .9f);
    }
}

/// <summary>滴血不漏。</summary>
internal sealed class NoDropStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n || Me is not { } me) return; var cup = Stage.Feet(me) + new Vector2(128, -300);
        Stage.Play(new Suspend { At = Stage.Chest(n), To = cup + new Vector2(0, 30) });
        Stage.Play(new Act { At = cup, Life = 1.05f, Draw = (a, p) => { Props.Glass(p.At(0, 0, .05f * MathF.Sin(a.Age * 12) * (1 - a.U(.6f, .8f)), 1.12f * a.Pop), .08f + .84f * Ease.InOut(a.U(.36f, .68f)), a.Age); var s = MathF.Sin(MathF.PI * a.U(.62f, .95f)); p.Star(-64, -16, 28 * s, Pal.Gold, a.Age); p.Star(70, 14, 22 * s, Pal.Bone, a.Age); } });
    }
}

/// <summary>追血。</summary>
internal sealed class PursuitStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n || Me is not { } me) { base.Wind(); return; }
        Angle = -.35f; Stage.Play(new Chase { From = Stage.Chest(me) + new Vector2(20, 30), To = Stage.Chest(n), Floor = Stage.Feet(n).Y, Lead = Math.Max(.06f, Stage.Lead) }); Sound.Play("slash", .7f, .08f);
    }
}

/// <summary>倒悬奇袭：一个倒挂的影子从头顶垂下来，一刀往下。</summary>
internal sealed class CeilingStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n) { base.Wind(); return; }
        var lead = Math.Max(.06f, Stage.Lead); var top = Stage.Chest(n) - new Vector2(0, Stage.Size(n).Y / 2 + 40); Angle = MathF.PI / 2 + .2f;
        Stage.Play(new Act { At = top, Life = lead + .5f, In = .05f, Out = .01f, Draw = (a, p) =>
        {
            var y = -760 * (1 - Ease.Out(a.Age / lead)) - 760 * Ease.In(a.U(lead + .24f, lead + .5f)); var sway = .06f * MathF.Sin(a.Age * 12); p.L(Pal.Blood, 2.6f, 0, y - 300, 0, y - 1500); Props.Shade(p.At(0, y - 306, MathF.PI + sway, .92f), new Color("180c14"), Ease.Back(a.U(lead * .6f, lead)));
            foreach (var s in (float[])[-1, 1]) Props.Bat(p.At(s * 178, y - 210 + 12 * MathF.Sin(a.Age * 14 + s), 0, .56f), MathF.Sin(a.Age * 40 + s));
        }, Cues = [(0, a => a.Halo(0, -150, 820, new Color("c2321e") with { A = .75f }))] }, back: true);
        Stage.Play(new Slash { Center = Stage.Chest(n) + new Vector2(-150, -40), Radius = 236, Tilt = 1.25f, Flat = .96f, Span = 1.35f, Width = .36f, Delay = Math.Max(0, lead - .06f), Sweep = .13f, Cue = "slash" });
    }
}

/// <summary>温柔审讯：审讯室的灯打在敌人头上。</summary>
internal sealed class LampStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        base.Wind(); if (Index > 0 || Foe is not { } n) return; var h = Stage.Size(n).Y + 170; var w = Math.Clamp(Stage.Size(n).X * .8f, 130, 260);
        foreach (var back in (bool[])[true, false]) Stage.Play(new Act { At = Stage.Feet(n) - new Vector2(0, h), Life = Stage.Lead + .85f, In = .1f, Draw = (a, p) =>
        {
            var sway = .10f * MathF.Exp(-a.Age * 2.2f) * MathF.Sin(a.Age * 9); var on = a.Age < .05f ? 0 : a.Age is > .09f and < .13f ? .3f : 1 - a.Close; var q = p.At(0, -200 * (1 - Ease.Out(a.Age / .1f)) - 200 * a.Close, sway);
            if (back) { q.N(new Color("ffe58a") with { A = .42f * on }, -50, 0, 50, 0, w, h, -w, h); q.Q(new Color("ffe58a") with { A = .4f * on }, 0, h, w, 20); } else { Props.Lamp(q); q.Q(Pal.Cream with { A = on }, 0, 1, 34, 8); }
        } }, back: back);
    }
}

/// <summary>枯萎：一朵红玫瑰在敌人头上开出来，随即褪色、垂头、掉瓣。</summary>
internal sealed class WitherStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return; var h = Stage.Size(n).Y / 2;
        Stage.Play(new Act { At = Stage.Chest(n) + new Vector2(Stage.Size(n).X * .32f, h), Life = 1.05f, In = .13f, Out = .2f, Draw = (a, p) =>
        {
            var dry = Ease.InOut(a.U(.18f, .6f)); var s = a.Pop; var tall = (h * 2 + 46) * s; var bow = 74 * dry; var stem = p.Bend(0, 0, 8 - 26 * dry, -tall * 1.06f, bow, -tall + 58 * dry); p.L(Props.Leaf.Lerp(new Color("6d6a48"), dry), 4, stem);
            p.K.Rose(p.P(bow, -tall + 62 * dry), 40 * s * (1 - .16f * dry), .4f + dry, (Pal.Roses[0].Face.Lerp(new Color("7b6257"), dry), Pal.Roses[0].Shade.Lerp(new Color("4a3831"), dry)), 3);
        }, Cues = [(.5f, a => { a.Petals.Light = (new("5a463d"), new("7b6257"), new("a08a7c")); a.Petals.PaleEvery = 1; a.Burst(66, -h * 2 + 10, 7, 170, 15, 1.2f, MathF.PI / 2, 1.2f); })] });
    }
}

/// <summary>葬花：一刀比一刀花瓣多，最后花落在敌人脚边。</summary>
internal sealed class BuryStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Land(Creature c)
    {
        base.Land(c); if (Stage.Of(c) is not { } n) return; var i = Index; var last = IsLast; var w = Math.Clamp(Stage.Size(n).X * .42f, 70, 130);
        Stage.Play(new Act { At = Stage.Chest(n), Life = last ? 1f : .05f, In = .2f, Out = .2f, Draw = (a, p) => { if (!last) return; var y = Stage.Size(n).Y / 2 - 8; for (var j = 0; j < 5; j++) { var s = a.Late(.06f + j * .05f); if (s > .03f) p.Rose((j - 2) * w * .55f, y - (j % 2 == 0 ? 0 : 20), (24 + j % 2 * 9) * s, j + 1, j + 1.4f * Ease.Out(a.Age / .5f)); } },
            Cues = [(0, a => a.Burst(0, -20, Math.Min(22, 5 + 4 * i + (last ? 6 : 0)), 640 + 60 * i, 19, 1.5f, Angle, 1.6f))] });
    }
}

/// <summary>斩断因缘打出时：她和敌人之间先绷起一根红线，再一刀斩断。</summary>
internal sealed class SeverStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n || Me is not { } me) { base.Wind(); return; }
        var lead = Math.Max(.05f, Stage.Lead); Angle = -1.22f; var from = Stage.Chest(me);
        Stage.Play(new Act { At = from, Life = lead, In = .01f, Out = .001f, Draw = (a, p) => { var to = a.To(Stage.Chest(n)) * Ease.Out(a.Age / (lead * .8f)); p.L(Pal.Blood, 5.5f, p.Bend(0, 0, to.X / 2, to.Y / 2 + 60 * (1 - a.Age / lead) + 12, to.X, to.Y)); } });
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n || Me is not { } me) return;
        Stage.Play(new Sever { From = Stage.Chest(me), To = [Stage.Chest(n)], Floor = Stage.Feet(me).Y });
    }
}

/// <summary>引渡：月下一条小船载着灯，从血河上驶过敌阵。</summary>
internal sealed class FerryStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        base.Wind(); if (Index > 0 || Group() is not { } g) return; var half = Math.Max(300, g.Half + 190); var lead = Stage.Lead;
        foreach (var back in (bool[])[true, false]) Stage.Play(new Act { At = new Vector2(g.Center.X, g.Floor), Life = lead + 1f, In = .16f, Out = .24f, Draw = (a, p) =>
        {
            var o = a.Open; var line = new List<Vector2>(); for (var i = 0; i <= 60; i++) { var x = -half + half * 2 * i / 60; line.Add(p.P(x, (back ? -16 : 6) + 6 * MathF.Sin(x * .021f - a.Age * 8))); }
            float Ends(float u) => MathF.Min(1, MathF.Min(u, 1 - u) * 5); 
            if (back)
            {
                p.Q(Pal.Moon with { A = .22f * o }, 0, -250, 190 * o, 190 * o); p.O(Pal.Moon, 0, -250, 132 * o, 132 * o); p.Q(Pal.Cream, -8, -258, 112 * o, 112 * o);
                var u = Ease.InOut(a.Age / a.Life); var bx = Mathf.Lerp(-half * .82f, half * .82f, u); Props.Boat(p.At(bx, -62 + 6 * MathF.Sin(bx * .021f - a.Age * 8), .06f * MathF.Sin(a.Age * 7), 1.7f * a.Pop), a.Age);
            }
            float Up(float v) => (back ? 26 : 13) * o * Ends(v); float Low(float v) => (back ? 16 : 8) * o * Ends(v); p.K.Band(line, Up, Low, Pal.Ink, 3.2f); p.K.Band(line, Up, Low, back ? Pal.Deep : Pal.Blood); p.K.Band(line, v => Up(v) * .9f, v => -Up(v) * .55f, back ? Pal.Blood : Pal.Rose);
        } }, back: back);
        Sound.Play("surge", .6f);
    }
}

/// <summary>久候：敌人身后的钟飞快走完，刀才落下。</summary>
internal sealed class WaitStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Index > 0 || Foe is not { } n) { base.Wind(); return; }
        var lead = Math.Max(.05f, Stage.Lead); Angle = -.09f; var r = Math.Clamp(Stage.Size(n).Y * .62f, 112, 170);
        Stage.Play(new Act { At = Stage.Chest(n) + new Vector2(0, -30), Life = lead + .55f, In = .07f, Draw = (a, p) =>
        {
            var u = Ease.InOut(a.Age / lead); var crack = a.U(lead + .1f, lead + .5f); foreach (var s in (float[])[-1, 1]) { if (crack <= 0 && s > 0) break; var q = p.At(0, s * 26 * crack, s * .1f * crack, a.Pop, false, 1 - crack); Props.Clock(q, r, -MathF.PI / 2 + MathF.Tau * 3 * u, -MathF.PI / 2 - 1.4f * (1 - u)); }
        } }, back: true);
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return; Stage.Play(new StillCut { At = Stage.Chest(n), Power = Power }); Sound.Play("slash", 1);
        Stage.Play(new Act { At = Stage.Chest(n), Life = .2f, Draw = (_, _) => { }, Cues = [(.12f, a => { a.Spray(0, 0, (int)(8 * Power), 760, 9, Stage.Size(n).Y / 2); a.Burst(0, 0, 4, 560, 16, 1.1f); })] });
    }
}

/// <summary>血河为你引渡：血月升起，一道大浪托着新月一样的刀光压过去。</summary>
internal sealed class RiverStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private Flood? _flood;
    protected override void Wind()
    {
        if (Index > 0 || Group() is not { } g || Me is not { } me) { base.Wind(); return; }
        var lead = Math.Max(.06f, Stage.Lead); Angle = -.3f;
        Stage.Play(new Act { At = g.Center + new Vector2(0, -110), Life = lead + .75f, In = .14f, Out = .22f, Draw = (a, p) => { Props.Disc(p, 262 * a.Pop, new("4a0a1c"), new("6b1228"), a.Age * .5f); p.O(new Color("b81f3a"), 0, 0, 176 * a.Pop, 176 * a.Pop); p.Q(new Color("d8364e"), -9, -9, 156 * a.Pop, 156 * a.Pop); } }, back: true);
        _flood = new Flood(new Vector2(Stage.Feet(me).X, g.Floor), g.Center, g.Half); _flood.Push(3, lead);
        Stage.Play(new Slash { Center = g.Center + new Vector2(-150, -10), Radius = 340, Tilt = MathF.PI / 2 - .3f, Flat = .96f, Span = 1.55f, Width = .42f, Delay = Math.Max(0, lead - .08f), Sweep = .16f, Linger = .36f, Line = 7, Cue = "slash", CueVolume = 1 });
    }
    protected override void Land(Creature c)
    {
        base.Land(c); if (Index > 0 || Stage.Of(c) is not { } n) return; _flood?.Break(Stage.Chest(n), Stage.Feet(n).Y);
        Stage.Play(new Act { At = Stage.Chest(n), Life = .05f, Draw = (_, _) => { }, Cues = [(0, a => a.Burst(0, 0, 16, 1000, 20, 1.6f, -.4f, 1.6f))] });
        MegaCrit.Sts2.Core.Nodes.NGame.Instance?.ScreenShake(MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeStrength.Medium, MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeDuration.Short);
    }
    public override void Finish() => _flood?.End();
}
